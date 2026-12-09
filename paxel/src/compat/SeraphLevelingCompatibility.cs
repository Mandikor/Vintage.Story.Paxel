using System;
using HarmonyLib;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace paxel.src.compat;

/// <summary>Reports successfully mined Paxel pattern blocks to Seraph Leveling.</summary>
public sealed class SeraphLevelingCompatibility : ModSystem
{
    private const string PatchId = "paxel.compat.seraphleveling";
    private Harmony? patcher;
    private System.Func<int, int>? getBlockPoints;
    private Action<IServerPlayer, int, BlockSelection>? processBlock;

    [ThreadStatic] private static (bool Active, PatternRoot? Root) packet;
    [ThreadStatic] private static (IServerPlayer Player, string ToolCode)? reportedTool;

    private readonly record struct PatternRoot(IServerPlayer Player, BlockPos Position, int BlockId);

    /// <summary>Binds the native progression methods when Seraph Leveling is installed.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        var seraph = api.ModLoader.GetModSystem("SeraphLeveling.SeraphLevelingModSystem");
        if (seraph == null || !api.ModLoader.IsModEnabled("seraphleveling")) return;

        try
        {
            Type type = seraph.GetType();
            Type[] breakArguments = { typeof(IServerPlayer), typeof(int), typeof(BlockSelection) };
            var points = AccessTools.DeclaredMethod(type, "GetBlockPoints", new[] { typeof(int) })
                ?? throw new MissingMethodException(type.FullName, "GetBlockPoints");
            var core = AccessTools.DeclaredMethod(type, "OnBlockBrokenCore", breakArguments)
                ?? throw new MissingMethodException(type.FullName, "OnBlockBrokenCore");
            var native = AccessTools.DeclaredMethod(type, "OnBlockBroken", breakArguments)
                ?? throw new MissingMethodException(type.FullName, "OnBlockBroken");
            var tool = AccessTools.DeclaredMethod(type, "GetHeldPickaxeCode", new[] { typeof(IServerPlayer) })
                ?? throw new MissingMethodException(type.FullName, "GetHeldPickaxeCode");
            var blockPacket = AccessTools.Method(
                "Vintagestory.Server.ServerSystemBlockSimulation:HandleBlockPlaceOrBreak")
                ?? throw new MissingMethodException("ServerSystemBlockSimulation", "HandleBlockPlaceOrBreak");

            var classify = points.CreateDelegate<System.Func<int, int>>(seraph);
            var report = core.CreateDelegate<Action<IServerPlayer, int, BlockSelection>>(seraph);
            patcher = new Harmony(PatchId);
            patcher.Patch(blockPacket,
                prefix: new HarmonyMethod(typeof(SeraphLevelingCompatibility), nameof(BeginBlockPacket)),
                finalizer: new HarmonyMethod(typeof(SeraphLevelingCompatibility), nameof(EndBlockPacket)));
            patcher.Patch(native,
                prefix: new HarmonyMethod(typeof(SeraphLevelingCompatibility), nameof(AllowNativeReport)));
            patcher.Patch(tool,
                prefix: new HarmonyMethod(typeof(SeraphLevelingCompatibility), nameof(UseReportedTool)));
            getBlockPoints = classify;
            processBlock = report;
            api.Logger.Notification("Paxel Seraph Leveling compatibility enabled for pattern mining.");
        }
        catch (Exception exception)
        {
            Dispose();
            api.Logger.Warning("Paxel Seraph Leveling compatibility unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Remembers the aimed block until the server finishes this block action.</summary>
    internal void BeginPattern(IServerPlayer player, BlockPos position, int blockId)
    {
        if (packet.Active && getBlockPoints?.Invoke(blockId) > 0)
            packet.Root = new PatternRoot(player, position.Copy(), blockId);
    }

    /// <summary>Runs native Seraph progression with the Paxel that broke the block, even if it wore out.</summary>
    internal void OnPatternBlockBroken(IServerPlayer player, string toolCode, int oldBlockId, BlockSelection block)
    {
        if (processBlock == null || getBlockPoints?.Invoke(oldBlockId) is not > 0) return;

        var previousTool = reportedTool;
        reportedTool = (player, toolCode);
        try
        {
            processBlock(player, oldBlockId, block);
        }
        finally
        {
            reportedTool = previousTool;
        }
    }

    /// <summary>Starts tracking the engine action that owns the native break notification.</summary>
    private static void BeginBlockPacket(out (bool Active, PatternRoot? Root) __state)
    {
        __state = packet;
        packet = (true, null);
    }

    /// <summary>Restores the previous tracking state even if the engine action fails.</summary>
    private static void EndBlockPacket((bool Active, PatternRoot? Root) __state) => packet = __state;

    /// <summary>Skips the native report for the aimed pattern block because the actual removals were reported.</summary>
    private static bool AllowNativeReport(IServerPlayer __0, int __1, BlockSelection __2) =>
        packet.Root is not { } root || !ReferenceEquals(root.Player, __0) ||
        root.BlockId != __1 || !root.Position.Equals(__2?.Position);

    /// <summary>Supplies the original Paxel item code during a direct progression report.</summary>
    private static bool UseReportedTool(IServerPlayer __0, ref string __result)
    {
        if (reportedTool is not { } tool || !ReferenceEquals(tool.Player, __0)) return true;
        __result = tool.ToolCode;
        return false;
    }

    /// <summary>Restores the native methods when this server session ends.</summary>
    public override void Dispose()
    {
        processBlock = null;
        getBlockPoints = null;
        patcher?.UnpatchAll(PatchId);
        patcher = null;
        base.Dispose();
    }
}
