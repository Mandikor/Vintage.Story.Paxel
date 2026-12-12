using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace paxel.src.compat;

/// <summary>Supplies Prosequor's native XP rules with the tool used for each Paxel target.</summary>
public sealed class ProsequorCompatibility : ModSystem
{
    private const string PatchId = "paxel.compat.prosequor";
    private Harmony? patcher;
    private ModSystem? prosequor;
    private FieldInfo? adapterField;
    private MethodInfo? reportMethod;
    [ThreadStatic] private static BlockBreak? current;

    /// <summary>Installs the optional server-side hook for Prosequor's block XP adapter.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("prosequor")) return;
        try
        {
            prosequor = api.ModLoader.GetModSystem("Prosequor.ProsequorModSystem")
                ?? throw new TypeLoadException("Prosequor.ProsequorModSystem");
            adapterField = AccessTools.DeclaredField(prosequor.GetType(), "blockBreakXpAdapter")
                ?? throw new MissingFieldException("ProsequorModSystem", "blockBreakXpAdapter");
            var adapter = adapterField.FieldType;
            reportMethod = AccessTools.DeclaredMethod(adapter, "NotifyBlockBroken",
                new[] { typeof(IPlayer), typeof(Block), typeof(BlockPos) })
                ?? throw new MissingMethodException(adapter.FullName, "NotifyBlockBroken");
            var notify = AccessTools.DeclaredMethod(adapter, "NotifyBlockBroken",
                new[] { typeof(string), typeof(Block), typeof(BlockPos), typeof(string), typeof(IPlayer) })
                ?? throw new MissingMethodException(adapter.FullName, "NotifyBlockBroken with caller override");

            patcher = new Harmony(PatchId);
            patcher.Patch(notify, prefix: new HarmonyMethod(typeof(ProsequorCompatibility), nameof(UsePaxelTool)));
            api.Logger.Notification("Paxel Prosequor compatibility enabled for block XP.");
        }
        catch (Exception exception)
        {
            Dispose();
            api.Logger.Warning("Paxel Prosequor compatibility unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Captures the player, original block and tool before the item slot can change.</summary>
    internal BlockBreak? BeginBlock(IWorldAccessor world, IPlayer? player, Block block, BlockPos position, EnumTool tool)
    {
        if (world.Side != EnumAppSide.Server || player is not IServerPlayer ||
            patcher == null || adapterField?.GetValue(prosequor) is not { } adapter || reportMethod == null)
            return null;

        return new BlockBreak(world, player, block, position, tool, adapter, reportMethod);
    }

    /// <summary>Lets Prosequor process one notification for the removed target through its own rules.</summary>
    private static bool UsePaxelTool(string? __0, Block __1, BlockPos __2, ref string? __3)
    {
        var target = current;
        if (target == null || __0 != target.Player.PlayerUID ||
            __1.Id != target.Block.Id || !target.Position.Equals(__2)) return true;

        if (target.Reported || !target.Removed) return false;
        target.Reported = true;
        __3 = target.Caller;
        return true;
    }

    /// <summary>Removes the adapter hook when the mod system shuts down.</summary>
    public override void Dispose()
    {
        patcher?.UnpatchAll(PatchId);
        patcher = null;
        base.Dispose();
    }

    /// <summary>Tracks one target across the native item and block callbacks.</summary>
    internal sealed class BlockBreak : IDisposable
    {
        private readonly BlockBreak? previous;
        private readonly IWorldAccessor world;
        private readonly object adapter;
        private readonly MethodInfo report;

        internal IPlayer Player { get; }
        internal Block Block { get; }
        internal BlockPos Position { get; }
        internal string Caller { get; }
        internal bool Reported { get; set; }
        internal bool Removed => world.BlockAccessor.GetBlock(Position).Id != Block.Id;

        /// <summary>Maps the target's tool to a registered code in Prosequor's tool collections.</summary>
        internal BlockBreak(IWorldAccessor world, IPlayer player, Block block, BlockPos position,
            EnumTool tool, object adapter, MethodInfo report)
        {
            this.world = world;
            this.adapter = adapter;
            this.report = report;
            Player = player;
            Block = block;
            Position = position.Copy();
            Caller = tool switch
            {
                EnumTool.Axe => "game:axe-felling-copper",
                EnumTool.Shovel => "game:shovel-copper",
                _ => "game:pickaxe-copper"
            };
            previous = current;
            current = this;
        }

        /// <summary>Reports a removal if a block override bypassed Prosequor's native hooks.</summary>
        internal void Complete()
        {
            if (!Reported && Removed)
                report.Invoke(adapter, new object[] { Player, Block, Position });
        }

        /// <summary>Restores the previous target even if a block callback fails.</summary>
        public void Dispose() => current = previous;
    }
}
