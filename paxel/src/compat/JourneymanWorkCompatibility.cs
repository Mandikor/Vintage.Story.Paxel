using System;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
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
        }
        catch (Exception exception)
        {
            Dispose();
            api.Logger.Warning("Paxel Journeyman work perks unavailable: {0}", exception.Message);
        }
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
