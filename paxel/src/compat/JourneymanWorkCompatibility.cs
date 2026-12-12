using System;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using paxel.src.item;

namespace paxel.src.compat;

/// <summary>Applies Journeyman's speed and wear perks for the Paxel's effective tool type.</summary>
public sealed class JourneymanWorkCompatibility : ModSystem
{
    private const string PatchId = "paxel.compat.journeymanskills.work";
    private const string AxeSpeed = "paxel:journeyman-axe-speed";
    private const string ShovelSpeed = "paxel:journeyman-shovel-speed";
    private Harmony? patcher;
    private ICoreServerAPI? server;
    private long listener;
    private ModSystem? journeyman;
    private FieldInfo? skillServer;
    private MethodInfo? getSkillData;
    private MethodInfo? getPerk;
    private MethodInfo? hasCapstone;
    private System.Func<Block, string, bool>? matchesBlock;

    [ThreadStatic] private static (ItemPaxel Paxel, EnumTool Tool)? work;

    /// <summary>Hooks native wear and synchronizes the extra speed multipliers to clients.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("journeymanskills")) return;
        try
        {
            journeyman = api.ModLoader.GetModSystem("JourneymanSkills.JourneymanSkillsMod")
                ?? throw new TypeLoadException("JourneymanSkills.JourneymanSkillsMod");
            Type modType = journeyman.GetType();
            skillServer = AccessTools.DeclaredField(modType, "Server")
                ?? throw new MissingFieldException(modType.FullName, "Server");
            getSkillData = RequiredMethod(skillServer.FieldType, "Data", typeof(IPlayer));
            getPerk = RequiredMethod(getSkillData.ReturnType, "Value", typeof(string), typeof(string));
            var patches = modType.Assembly.GetType("JourneymanSkills.Patches", throwOnError: true)!;
            var wear = RequiredMethod(patches, "DamageItemPrefix", typeof(object[]));
            patcher = new Harmony(PatchId);
            patcher.Patch(wear, transpiler: new HarmonyMethod(typeof(JourneymanWorkCompatibility), nameof(UseEffectiveTool)));
            server = api;
            listener = api.Event.RegisterGameTickListener(SyncSpeed, 200);
            InstallYieldHooks(modType.Assembly, api.Logger);
        }
        catch (Exception exception)
        {
            Dispose();
            api.Logger.Warning("Paxel Journeyman work perks unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Separates Journeyman's wood and digging bonus from the incoming aimed-block multiplier.</summary>
    private void InstallYieldHooks(Assembly assembly, ILogger logger)
    {
        try
        {
            Type sources = assembly.GetType("JourneymanSkills.XpSources", throwOnError: true)!;
            hasCapstone = RequiredMethod(getSkillData!.ReturnType, "Cap", typeof(string), typeof(string));
            matchesBlock = RequiredMethod(sources, "Is", typeof(Block), typeof(string))
                .CreateDelegate<System.Func<Block, string, bool>>();
            var before = RequiredMethod(sources, "OnBreakBlock", typeof(IServerPlayer), typeof(BlockSelection),
                typeof(float).MakeByRefType(), typeof(EnumHandling).MakeByRefType());
            patcher!.Patch(before,
                prefix: new HarmonyMethod(typeof(JourneymanWorkCompatibility), nameof(BeforeNativeYield)),
                postfix: new HarmonyMethod(typeof(JourneymanWorkCompatibility), nameof(AfterNativeYield)));
        }
        catch (Exception exception)
        {
            matchesBlock = null;
            logger.Warning("Paxel Journeyman yield perks unavailable: {0}", exception.Message);
        }
    }

    private enum YieldKind { None, Logs, Foliage, Digging }

    /// <summary>Classifies the block with Journeyman's own matching rules.</summary>
    private YieldKind ClassifyYield(Block block)
    {
        var matches = matchesBlock;
        if (matches == null) return YieldKind.None;
        if (matches(block, "log-grown-*") || matches(block, "logsection-grown-*")) return YieldKind.Logs;
        if (matches(block, "leaves-*") || matches(block, "leavesbranchy-*")) return YieldKind.Foliage;
        return matches(block, "rawclay-*") || matches(block, "peat-*") || matches(block, "saltpeter-*")
            ? YieldKind.Digging : YieldKind.None;
    }

    /// <summary>Saves the incoming multiplier before Journeyman evaluates the aimed Paxel block.</summary>
    private static void BeforeNativeYield(IServerPlayer __0, BlockSelection __1, float __2, out float? __state)
    {
        __state = null;
        if (__0?.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible is not ItemPaxel ||
            __1?.Position == null || __0.Entity?.World is not { } world) return;
        var work = world.Api.ModLoader.GetModSystem<JourneymanWorkCompatibility>();
        if (work?.matchesBlock != null && work.ClassifyYield(world.BlockAccessor.GetBlock(__1.Position)) != YieldKind.None &&
            world.Api.ModLoader.GetModSystem<JourneymanSkillsCompatibility>()?.IsUnplaced(__1.Position) == true)
            __state = __2;
    }

    /// <summary>Removes the aimed-block bonus and preserves Journeyman's zero-drop result for free blocks.</summary>
    private static void AfterNativeYield(ref float __2, float? __state)
    {
        if (__state.HasValue && __2 > 0f) __2 = __state.Value;
    }

    /// <summary>Applies the eligible wood or digging perk to this block's existing drop multiplier.</summary>
    internal float ApplyYield(IPlayer? player, Block block, BlockPos position, EnumTool tool, float drops)
    {
        if (server == null || player?.WorldData.CurrentGameMode != EnumGameMode.Survival || drops <= 0f) return drops;
        var kind = ClassifyYield(block);
        if (kind == YieldKind.None || kind == YieldKind.Logs && tool != EnumTool.Axe ||
            server.ModLoader.GetModSystem<JourneymanSkillsCompatibility>()?.IsUnplaced(position) != true ||
            skillServer?.GetValue(journeyman) is not { } skills ||
            getSkillData?.Invoke(skills, new object[] { player }) is not { } data) return drops;

        float bonus = kind switch
        {
            YieldKind.Logs => ReadPerk(data, "woodcutting", "lumberjack") +
                (hasCapstone?.Invoke(data, new object[] { "woodcutting", "lumberbaron" }) is true ? 0.2f : 0f),
            YieldKind.Foliage => ReadPerk(data, "woodcutting", "canopygleaner"),
            _ => ReadPerk(data, "digging", "claydigger")
        };
        return drops * (1f + Math.Max(0f, bonus));
    }

    /// <summary>Reads the learned perks from Journeyman's server data and syncs changed values.</summary>
    private void SyncSpeed(float dt)
    {
        if (skillServer?.GetValue(journeyman) is not { } skills || server == null) return;
        foreach (var player in server.World.AllOnlinePlayers)
        {
            if (player is not IServerPlayer { ConnectionState: EnumClientState.Playing } ||
                player.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible is not ItemPaxel ||
                player.Entity?.WatchedAttributes is not { } attributes ||
                getSkillData?.Invoke(skills, new object[] { player }) is not { } data) continue;

            UpdateSpeed(attributes, AxeSpeed, ReadPerk(data, "woodcutting", "swiftaxe"));
            UpdateSpeed(attributes, ShovelSpeed, ReadPerk(data, "digging", "swiftshovel"));
        }
    }

    /// <summary>Reads the current rank's speed bonus without duplicating Journeyman's perk values.</summary>
    private float ReadPerk(object data, string skill, string perk) =>
        getPerk?.Invoke(data, new object[] { skill, perk }) is float value && float.IsFinite(value) ? value : 0f;

    /// <summary>Publishes a speed bonus only when it changes.</summary>
    private static void UpdateSpeed(Vintagestory.API.Datastructures.SyncedTreeAttribute attributes, string key, float value)
    {
        if (attributes.GetFloat(key) == value) return;
        attributes.SetFloat(key, value);
        attributes.MarkPathDirty(key);
    }

    /// <summary>Adds axe and shovel speed where the game does not read Journeyman's native mining stat.</summary>
    internal static float SpeedMultiplier(ICoreAPI api, IPlayer? player, EnumBlockMaterial material)
    {
        if (player == null || !api.ModLoader.IsModEnabled("journeymanskills")) return 1f;
        string? key = ItemPaxel.ToolForMaterial(material) switch
        {
            EnumTool.Axe => AxeSpeed,
            EnumTool.Shovel => ShovelSpeed,
            _ => null
        };
        // Swift Pick already applies through the native miningSpeedMul stat for stone and ore.
        return key == null ? 1f : 1f + player.Entity.WatchedAttributes.GetFloat(key);
    }

    /// <summary>Supplies the effective tool for a scoped Paxel block break or tree wear call.</summary>
    internal static WearScope? ForBlock(ICoreAPI api, ItemPaxel paxel, EnumTool tool) =>
        api.Side == EnumAppSide.Server && api.ModLoader.IsModEnabled("journeymanskills") ? new WearScope(paxel, tool) : null;

    /// <summary>Redirects only Journeyman's tool checks so its native wear roll remains in charge.</summary>
    private static IEnumerable<CodeInstruction> UseEffectiveTool(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        var tool = AccessTools.DeclaredField(typeof(CollectibleObject), nameof(CollectibleObject.Tool));
        var read = RequiredMethod(typeof(JourneymanWorkCompatibility), nameof(ReadTool), typeof(CollectibleObject));
        LocalBuilder? local = null;
        foreach (var instruction in instructions)
        {
            if (!Equals(instruction.operand, tool) ||
                (instruction.opcode != OpCodes.Ldfld && instruction.opcode != OpCodes.Ldflda))
            {
                yield return instruction;
                continue;
            }

            yield return new CodeInstruction(OpCodes.Call, read).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
            if (instruction.opcode != OpCodes.Ldflda) continue;
            local ??= generator.DeclareLocal(typeof(EnumTool?));
            yield return new CodeInstruction(OpCodes.Stloc, local);
            yield return new CodeInstruction(OpCodes.Ldloca, local);
        }
    }

    /// <summary>Returns the effective tool for the scoped Paxel and the declared tool otherwise.</summary>
    private static EnumTool? ReadTool(CollectibleObject collectible) =>
        work is { } scope && ReferenceEquals(scope.Paxel, collectible) ? scope.Tool : collectible.Tool;

    /// <summary>Resolves a required compatibility method by signature.</summary>
    private static MethodInfo RequiredMethod(Type type, string name, params Type[] parameters) =>
        AccessTools.DeclaredMethod(type, name, parameters) ?? throw new MissingMethodException(type.FullName, name);

    /// <summary>Removes the wear patch and speed synchronization when the server session ends.</summary>
    public override void Dispose()
    {
        if (server != null) server.Event.UnregisterGameTickListener(listener);
        server = null;
        patcher?.UnpatchAll(PatchId);
        patcher = null;
        base.Dispose();
    }

    /// <summary>Keeps the effective tool local to the current break and restores nested state.</summary>
    internal sealed class WearScope : IDisposable
    {
        private readonly (ItemPaxel Paxel, EnumTool Tool)? previous = work;

        /// <summary>Sets the tool type used for the current break.</summary>
        internal WearScope(ItemPaxel paxel, EnumTool tool) => work = (paxel, tool);

        /// <summary>Restores the previous work context.</summary>
        public void Dispose() => work = previous;
    }
}
