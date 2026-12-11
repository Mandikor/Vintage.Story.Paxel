using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using paxel.src.item;

namespace paxel.src.compat;

/// <summary>Provides the effective tool type to Ardyn and keeps Paxel in charge of mining patterns.</summary>
public sealed class ArdynWorkCompatibility : ModSystem
{
    private static readonly Harmony Patcher = new("paxel.compat.ardyn-work");
    private static readonly object Gate = new();
    private static readonly HashSet<MethodInfo> Patched = new();
    private static readonly HashSet<MethodInfo> Failed = new();
    private static readonly FieldInfo ToolField = AccessTools.Field(typeof(CollectibleObject), nameof(CollectibleObject.Tool));
    private static readonly MethodInfo Resolver = AccessTools.Method(typeof(ArdynWorkCompatibility), nameof(ReadTool));
    private static readonly MethodInfo PickResolver = AccessTools.Method(typeof(ArdynWorkCompatibility), nameof(IsPickaxe));
    private static readonly MethodInfo Speed = AccessTools.Method(typeof(CollectibleObject), nameof(CollectibleObject.GetMiningSpeed));
    private static readonly MethodInfo Wear = AccessTools.Method(typeof(CollectibleObject), nameof(CollectibleObject.DamageItem));
    private static readonly MethodInfo Break = AccessTools.Method(typeof(CollectibleObject), nameof(CollectibleObject.OnBlockBrokenWith));
    private static readonly MethodInfo ModeResolver = AccessTools.Method(typeof(ArdynWorkCompatibility), nameof(UsePaxelMode));
    private static long nextScan;
    private static int users;
    private bool acquired;

    [ThreadStatic] private static ToolScope? current;

    /// <summary>Enables compatibility for the client session when Ardyn is loaded.</summary>
    public override void StartClientSide(ICoreClientAPI api) => Acquire(api);

    /// <summary>Enables compatibility for the server session when Ardyn is loaded.</summary>
    public override void StartServerSide(ICoreServerAPI api) => Acquire(api);

    /// <summary>Keeps shared patches alive while either game side is active.</summary>
    private void Acquire(ICoreAPI api)
    {
        if (!api.ModLoader.IsModEnabled("ardynleveling")) return;
        lock (Gate)
        {
            users++;
            nextScan = 0;
            acquired = true;
        }
    }

    /// <summary>Uses the target's tool type until the current speed or wear call completes.</summary>
    internal static ToolScope? ForBlock(ICoreAPI api, ItemPaxel paxel, Block? block, Entity? treeWorker = null,
        FieldInfo? workerField = null)
    {
        if (block == null || !api.ModLoader.IsModEnabled("ardynleveling")) return null;
        RefreshHooks(api.Logger);
        return new ToolScope(paxel, ItemPaxel.ToolForMaterial(block.BlockMaterial), treeWorker, workerField);
    }

    /// <summary>Finds the currently installed Ardyn callbacks, including callbacks replaced by a script reload.</summary>
    private static void RefreshHooks(ILogger logger)
    {
        lock (Gate)
        {
            long now = Environment.TickCount64;
            if (now < nextScan) return;
            nextScan = now + 1000;
            var targets = new HashSet<MethodInfo>();
            CollectHooks(Harmony.GetPatchInfo(Speed)?.Postfixes, targets, "Speed", "EarthSpeed", "Work");
            CollectHooks(Harmony.GetPatchInfo(Wear)?.Prefixes, targets, "Wear", "EarthWear");
            var breaking = Harmony.GetPatchInfo(Break);
            CollectHooks(breaking?.Prefixes, targets, "BeforeBreak");
            CollectHooks(breaking?.Postfixes, targets, "AfterBreak");
            foreach (var method in Patched.Where(method => !targets.Contains(method)).ToArray())
            {
                Patcher.Unpatch(method, HarmonyPatchType.Transpiler, Patcher.Id);
                Patched.Remove(method);
            }
            Failed.IntersectWith(targets);
            foreach (var method in targets)
            {
                if (Patched.Contains(method) || Failed.Contains(method)) continue;
                try
                {
                    string transpiler = method.Name is "BeforeBreak" or "AfterBreak"
                        ? nameof(UseSingleModeForPaxel) : nameof(UseEffectiveTool);
                    Patcher.Patch(method, transpiler: new HarmonyMethod(typeof(ArdynWorkCompatibility), transpiler));
                    Patched.Add(method);
                }
                catch (Exception exception)
                {
                    Failed.Add(method);
                    logger.Warning("Paxel Ardyn Leveling work talent hook {0} unavailable: {1}", method.Name, exception.Message);
                }
            }
        }
    }

    /// <summary>Resolves each generated Ardyn wrapper to its script method and catalog matcher.</summary>
    private static void CollectHooks(IEnumerable<Patch>? patches, HashSet<MethodInfo> targets, params string[] names)
    {
        if (patches == null) return;
        foreach (var patch in patches)
        {
            var callback = patch.PatchMethod;
            if (!names.Contains(callback.Name)) continue;
            if (callback.DeclaringType?.Assembly.GetName().Name?.StartsWith("ArdynCallbacks_", StringComparison.Ordinal) == true)
                callback = PatchProcessor.GetOriginalInstructions(callback).Select(i => i.operand).OfType<MethodInfo>()
                    .FirstOrDefault(method => method.Name == callback.Name) ?? callback;

            var type = callback.DeclaringType;
            switch (type?.FullName)
            {
                case "ArdynContent.MiningAbilities.MiningAbilities":
                    targets.Add(callback);
                    break;
                case "ArdynContent.ReviewedActivities.ReviewedActivities":
                    if (callback.Name is "EarthSpeed" or "EarthWear") targets.Add(callback);
                    break;
                case "ArdynCatalog.Work.WorkEffects":
                case "ArdynCatalog.Wear.WearEffects":
                    var catalog = type.Assembly.GetType(type.Namespace + ".C");
                    if (catalog != null && AccessTools.DeclaredMethod(catalog, "Matches") is { } matches)
                        targets.Add(matches);
                    break;
            }
        }
    }

    /// <summary>Keeps Ardyn's XP and talent hooks active while blocking its secondary patterns for Paxel.</summary>
    private static IEnumerable<CodeInstruction> UseSingleModeForPaxel(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        LocalBuilder? stack = null;
        foreach (var instruction in instructions)
        {
            if (instruction.opcode != OpCodes.Call || instruction.operand is not MethodInfo method ||
                method.Name != "Mode" || method.DeclaringType?.FullName != "ArdynContent.MiningAbilities.MiningAbilities" ||
                method.ReturnType != typeof(string) || !method.GetParameters().Select(parameter => parameter.ParameterType)
                    .SequenceEqual(new[] { typeof(Entity), typeof(ItemStack) }))
            {
                yield return instruction;
                continue;
            }

            stack ??= generator.DeclareLocal(typeof(ItemStack));
            yield return new CodeInstruction(OpCodes.Dup).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
            yield return new CodeInstruction(OpCodes.Stloc, stack);
            yield return instruction;
            yield return new CodeInstruction(OpCodes.Ldloc, stack);
            yield return new CodeInstruction(OpCodes.Call, ModeResolver);
        }
        if (stack == null) throw new InvalidOperationException("No supported Ardyn mining mode checks found.");
    }

    /// <summary>Uses Ardyn's single-block mode whenever Paxel owns the target selection.</summary>
    private static string UsePaxelMode(string mode, ItemStack stack) => stack.Collectible is ItemPaxel ? "single" : mode;

    /// <summary>Redirects only Ardyn's tool checks, leaving the shared collectible field intact.</summary>
    private static IEnumerable<CodeInstruction> UseEffectiveTool(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        LocalBuilder? local = null;
        bool replaced = false;
        foreach (var instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method &&
                method.Name == "Pick" && method.DeclaringType?.FullName == "ArdynContent.MiningAbilities.MiningAbilities")
            {
                replaced = true;
                yield return new CodeInstruction(OpCodes.Call, PickResolver).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
            }
            else if (Equals(instruction.operand, ToolField) &&
                (instruction.opcode == OpCodes.Ldfld || instruction.opcode == OpCodes.Ldflda))
            {
                replaced = true;
                yield return new CodeInstruction(OpCodes.Call, Resolver).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
                if (instruction.opcode == OpCodes.Ldflda)
                {
                    local ??= generator.DeclareLocal(typeof(EnumTool?));
                    yield return new CodeInstruction(OpCodes.Stloc, local);
                    yield return new CodeInstruction(OpCodes.Ldloca, local);
                }
            }
            else yield return instruction;
        }
        if (!replaced) throw new InvalidOperationException("No supported Ardyn tool checks found.");
    }

    /// <summary>Returns the effective tool for the scoped Paxel and the declared tool for other collectibles.</summary>
    private static EnumTool? ReadTool(CollectibleObject collectible) =>
        current is { } scope && ReferenceEquals(scope.Paxel, collectible) ? scope.Tool : collectible.Tool;

    /// <summary>Checks Ardyn's mining wear requirement using the current tool context.</summary>
    private static bool IsPickaxe(ItemSlot slot) =>
        slot?.Itemstack?.Collectible is { } collectible && ReadTool(collectible) == EnumTool.Pickaxe;

    /// <summary>Removes the shared compatibility patches after the last side unloads.</summary>
    public override void Dispose()
    {
        lock (Gate)
        {
            if (acquired && --users == 0)
            {
                Patcher.UnpatchAll(Patcher.Id);
                Patched.Clear();
                Failed.Clear();
            }
            acquired = false;
        }
        base.Dispose();
    }

    /// <summary>Restores the previous tool and Ardyn worker after a nested call.</summary>
    internal sealed class ToolScope : IDisposable
    {
        private readonly ToolScope? previous;
        private readonly FieldInfo? workerField;
        private readonly object? previousWorker;
        internal ItemPaxel Paxel { get; }
        internal EnumTool Tool { get; }

        /// <summary>Sets the effective tool and optionally enters Ardyn's tree worker context.</summary>
        internal ToolScope(ItemPaxel paxel, EnumTool tool, Entity? treeWorker, FieldInfo? workerField)
        {
            Paxel = paxel;
            Tool = tool;
            previous = current;
            this.workerField = workerField;
            if (workerField != null)
            {
                previousWorker = workerField.GetValue(null);
                workerField.SetValue(null, treeWorker);
            }
            current = this;
        }

        /// <summary>Restores both contexts when the scoped call exits.</summary>
        public void Dispose()
        {
            current = previous;
            workerField?.SetValue(null, previousWorker);
        }
    }
}
