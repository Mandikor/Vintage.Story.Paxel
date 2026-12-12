using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using paxel.src.item;

namespace paxel.src.compat;

/// <summary>Reports removed pattern blocks to Journeyman Skills while keeping Paxel in charge of the pattern.</summary>
public sealed class JourneymanSkillsCompatibility : ModSystem
{
    private const string PatchId = "paxel.compat.journeymanskills";
    private Harmony? patcher;
    private ModSystem? journeyman;
    private FieldInfo? serverField;
    private FieldInfo? sourcesField;
    private MethodInfo? reportMethod;
    private Action<IServerPlayer, int, BlockSelection>? report;

    [ThreadStatic] private static (bool Active, IServerPlayer? Player, PatternRoot? Root) packet;
    [ThreadStatic] private static (IServerPlayer Player, EnumTool Tool)? replay;

    private readonly record struct PatternRoot(BlockPos Position, int BlockId);

    /// <summary>Installs the server-side XP and expansion guards when Journeyman Skills is loaded.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("journeymanskills")) return;
        try
        {
            journeyman = api.ModLoader.GetModSystem("JourneymanSkills.JourneymanSkillsMod")
                ?? throw new TypeLoadException("JourneymanSkills.JourneymanSkillsMod");
            serverField = AccessTools.DeclaredField(journeyman.GetType(), "Server")
                ?? throw new MissingFieldException("JourneymanSkillsMod", "Server");
            sourcesField = AccessTools.DeclaredField(serverField.FieldType, "Sources")
                ?? throw new MissingFieldException("SkillServer", "Sources");
            Type sources = sourcesField.FieldType;
            reportMethod = RequiredMethod(sources, "OnDidBreakBlock",
                typeof(IServerPlayer), typeof(int), typeof(BlockSelection));
            var before = RequiredMethod(sources, "OnBreakBlockEvent", typeof(IServerPlayer),
                typeof(BlockSelection), typeof(float).MakeByRefType(), typeof(EnumHandling).MakeByRefType());
            var heldTool = RequiredMethod(sources, "HeldTool", typeof(IServerPlayer));
            var area = RequiredMethod(sources, "AreaBreak", typeof(IServerPlayer), typeof(BlockPos),
                typeof(BlockFacing), typeof(System.Func<Block, bool>), typeof(float), typeof(string));
            var vein = RequiredMethod(sources, "VeinMine", typeof(IServerPlayer), typeof(BlockPos), typeof(Block));
            var blockPacket = AccessTools.Method("Vintagestory.Server.ServerSystemBlockSimulation:HandleBlockPlaceOrBreak")
                ?? throw new MissingMethodException("ServerSystemBlockSimulation", "HandleBlockPlaceOrBreak");

            patcher = new Harmony(PatchId);
            patcher.Patch(blockPacket, prefix: Hook(nameof(BeginPacket)), finalizer: Hook(nameof(EndPacket)));
            patcher.Patch(before, prefix: Hook(nameof(RememberPaxel)));
            patcher.Patch(reportMethod, prefix: Hook(nameof(AllowNativeReport)));
            patcher.Patch(heldTool, prefix: Hook(nameof(UseReportedTool)));
            patcher.Patch(area, prefix: Hook(nameof(AllowExpansion)));
            patcher.Patch(vein, prefix: Hook(nameof(AllowExpansion)));
            api.Logger.Notification("Paxel Journeyman Skills compatibility enabled for pattern XP.");
        }
        catch (Exception exception)
        {
            Dispose();
            api.Logger.Warning("Paxel Journeyman Skills compatibility unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Marks the aimed block so the regular event cannot count it a second time.</summary>
    internal void BeginPattern(IServerPlayer player, BlockPos position, int blockId)
    {
        if (packet.Active && GetReporter() != null)
            packet = (true, player, new PatternRoot(position.Copy(), blockId));
    }

    /// <summary>Runs Journeyman's native progression rules for one actual removal.</summary>
    internal void OnPatternBlockBroken(IServerPlayer player, Block block, BlockSelection selection, EnumTool tool)
    {
        var reportBlock = GetReporter();
        if (reportBlock == null) return;
        var previous = replay;
        replay = (player, tool);
        try
        {
            reportBlock(player, block.Id, selection);
        }
        finally
        {
            replay = previous;
        }
    }

    /// <summary>Binds to the progression instance once Journeyman finishes starting its server system.</summary>
    private Action<IServerPlayer, int, BlockSelection>? GetReporter()
    {
        if (report != null) return report;
        if (journeyman == null || serverField?.GetValue(journeyman) is not { } server ||
            sourcesField?.GetValue(server) is not { } sources || reportMethod == null) return null;
        return report = reportMethod.CreateDelegate<Action<IServerPlayer, int, BlockSelection>>(sources);
    }

    /// <summary>Tracks the lifetime of the engine's break event, including any tool replacement.</summary>
    private static void BeginPacket(out (bool Active, IServerPlayer? Player, PatternRoot? Root) __state)
    {
        __state = packet;
        packet = (true, null, null);
    }

    /// <summary>Restores the previous packet state after the engine finishes the action.</summary>
    private static void EndPacket((bool Active, IServerPlayer? Player, PatternRoot? Root) __state) => packet = __state;

    /// <summary>Remembers that the vanilla break began with a Paxel, even if it breaks during the action.</summary>
    private static void RememberPaxel(IServerPlayer __0)
    {
        if (packet.Active && HoldsPaxel(__0)) packet.Player = __0;
    }

    /// <summary>Suppresses the engine report for a pattern's aimed position, while allowing direct reports.</summary>
    private static bool AllowNativeReport(IServerPlayer __0, int __1, BlockSelection __2) =>
        ReferenceEquals(replay?.Player, __0) || !ReferenceEquals(packet.Player, __0) ||
        packet.Root is not { } root || root.BlockId != __1 || !root.Position.Equals(__2?.Position);

    /// <summary>Uses the original block's effective tool when replaying its progression event.</summary>
    private static bool UseReportedTool(IServerPlayer __0, ref EnumTool? __result)
    {
        if (replay is not { } current || !ReferenceEquals(current.Player, __0)) return true;
        __result = current.Tool;
        return false;
    }

    /// <summary>Disables Journeyman's secondary patterns for Paxel actions only.</summary>
    private static bool AllowExpansion(IServerPlayer __0) =>
        !ReferenceEquals(replay?.Player, __0) && !ReferenceEquals(packet.Player, __0) && !HoldsPaxel(__0);

    /// <summary>Checks whether the player is currently holding a Paxel.</summary>
    private static bool HoldsPaxel(IServerPlayer player) =>
        player?.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible is ItemPaxel;

    /// <summary>Resolves a required Journeyman method by its exact signature.</summary>
    private static MethodInfo RequiredMethod(Type type, string name, params Type[] parameters) =>
        AccessTools.DeclaredMethod(type, name, parameters) ?? throw new MissingMethodException(type.FullName, name);

    /// <summary>Creates a Harmony callback for the named compatibility method.</summary>
    private static HarmonyMethod Hook(string name) => new(typeof(JourneymanSkillsCompatibility), name);

    /// <summary>Removes the server's compatibility patches and releases the progression instance.</summary>
    public override void Dispose()
    {
        patcher?.UnpatchAll(PatchId);
        patcher = null;
        report = null;
        journeyman = null;
        base.Dispose();
    }
}
