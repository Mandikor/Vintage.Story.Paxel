using System;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using paxel.src.item;
using Vintagestory.API.Server;

namespace paxel.src.compat;

/// <summary>Integrates Fortunate and Durable with Paxel mining.</summary>
public sealed class KrpgEnchantmentCompatibility : ModSystem
{
    private Harmony? patcher;
    private Harmony? durablePatcher;
    private static readonly System.Reflection.MethodInfo WalkBehaviors =
        AccessTools.Method(typeof(CollectibleObject), "WalkBehaviors");
    private static readonly Action<CollectibleObject, CollectibleBehaviorDelegate, Action> WalkNormally =
        AccessTools.MethodDelegate<Action<CollectibleObject, CollectibleBehaviorDelegate, Action>>(WalkBehaviors);
    [ThreadStatic] private static ToolScope? current;

    /// <summary>Installs the optional drop and durability patches on the server.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("krpgenchantment")) return;
        try
        {
            var behavior = AccessTools.TypeByName("KRPGLib.Enchantment.EnchantmentBlockBehavior")
                ?? throw new TypeLoadException("KRPG Enchantment block behavior");
            var method = AccessTools.DeclaredMethod(behavior, "GetFortunateMul", new[] { typeof(ItemStack), typeof(int) })
                ?? throw new MissingMethodException(behavior.FullName, "GetFortunateMul");
            patcher = new Harmony("paxel.compat.krpgenchantment");
            patcher.Patch(method, transpiler: new HarmonyMethod(typeof(KrpgEnchantmentCompatibility), nameof(UseEffectiveTool)));
        }
        catch (Exception exception)
        {
            patcher?.UnpatchAll(patcher.Id);
            patcher = null;
            api.Logger.Warning("Paxel Fortunate compatibility unavailable: {0}", exception.Message);
        }

        if (!api.ModLoader.IsModEnabled("toolsmith")) return;
        try
        {
            var damage = AccessTools.DeclaredMethod(typeof(CollectibleObject), nameof(CollectibleObject.DamageItem),
                new[] { typeof(IWorldAccessor), typeof(Vintagestory.API.Common.Entities.Entity), typeof(ItemSlot), typeof(int), typeof(bool) });
            durablePatcher = new Harmony("paxel.compat.krpgenchantment.durable");
            durablePatcher.Patch(damage, transpiler: new HarmonyMethod(typeof(KrpgEnchantmentCompatibility), nameof(OrderDamageBehaviors)));
        }
        catch (Exception exception)
        {
            durablePatcher?.UnpatchAll(durablePatcher.Id);
            durablePatcher = null;
            api.Logger.Warning("Paxel Durable compatibility unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Changes behavior order only in the damage call shared by mining and tree felling.</summary>
    private static IEnumerable<CodeInstruction> OrderDamageBehaviors(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        if (code.Count(instruction => instruction.Calls(WalkBehaviors)) != 1)
            throw new InvalidOperationException("Unrecognized DamageItem behavior dispatch.");
        foreach (var instruction in code)
        {
            if (instruction.Calls(WalkBehaviors))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_1).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
                yield return CodeInstruction.Call(typeof(KrpgEnchantmentCompatibility), nameof(WalkDamageBehaviors));
            }
            else yield return instruction;
        }
    }

    /// <summary>Lets Durable adjust the shared damage amount before Toolsmith consumes it.</summary>
    private static void WalkDamageBehaviors(CollectibleObject collectible, CollectibleBehaviorDelegate onBehavior,
        Action defaultAction, IWorldAccessor world)
    {
        if (collectible is not ItemPaxel || world.Side != EnumAppSide.Server)
        {
            WalkNormally(collectible, onBehavior, defaultAction);
            return;
        }

        var behaviors = collectible.CollectibleBehaviors;
        int toolsmith = Array.FindIndex(behaviors, behavior =>
            behavior.GetType().FullName == "Toolsmith.ToolTinkering.Behaviors.CollectibleBehaviorTinkeredTools");
        int durable = Array.FindIndex(behaviors, behavior =>
            behavior.GetType().FullName == "KRPGLib.Enchantment.EnchantmentBehavior");
        if (toolsmith < 0 || durable <= toolsmith)
        {
            WalkNormally(collectible, onBehavior, defaultAction);
            return;
        }

        bool runDefault = true;
        for (int i = 0; i < behaviors.Length; i++)
        {
            // Move Durable directly before Toolsmith and keep every other callback in its original order.
            int index = i == toolsmith ? durable : i > toolsmith && i <= durable ? i - 1 : i;
            EnumHandling handling = EnumHandling.PassThrough;
            onBehavior(behaviors[index], ref handling);
            if (handling == EnumHandling.PreventSubsequent) return;
            if (handling == EnumHandling.PreventDefault) runDefault = false;
        }
        if (runDefault) defaultAction();
    }

    /// <summary>Records the effective tool for the current break without changing the registered item type.</summary>
    internal static IDisposable? ForBlock(ICoreAPI api, ItemStack? stack, EnumTool tool) =>
        stack?.Collectible is ItemPaxel && api.Side == EnumAppSide.Server && api.ModLoader.IsModEnabled("krpgenchantment")
            ? new ToolScope(stack.Collectible, tool)
            : null;

    /// <summary>Replaces Fortunate's single read of the registered tool field.</summary>
    private static IEnumerable<CodeInstruction> UseEffectiveTool(IEnumerable<CodeInstruction> instructions)
    {
        var tool = AccessTools.Field(typeof(CollectibleObject), nameof(CollectibleObject.Tool));
        var code = instructions.ToList();
        if (code.Count(instruction => instruction.LoadsField(tool)) != 1)
            throw new InvalidOperationException("Unrecognized Fortunate tool lookup.");
        foreach (var instruction in code)
        {
            if (instruction.LoadsField(tool))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(KrpgEnchantmentCompatibility), nameof(ReadTool));
            }
            yield return instruction;
        }
    }

    /// <summary>Uses the original tool type outside the Paxel break.</summary>
    private static EnumTool? ReadTool(CollectibleObject collectible) =>
        current is { } scope && ReferenceEquals(scope.Collectible, collectible) ? scope.Tool : collectible.Tool;

    /// <summary>Removes the optional patches on shutdown.</summary>
    public override void Dispose()
    {
        patcher?.UnpatchAll(patcher.Id);
        durablePatcher?.UnpatchAll(durablePatcher.Id);
        base.Dispose();
    }

    /// <summary>Restores the previous tool when a break callback ends.</summary>
    private sealed class ToolScope : IDisposable
    {
        private readonly ToolScope? previous = current;
        internal CollectibleObject Collectible { get; }
        internal EnumTool Tool { get; }

        internal ToolScope(CollectibleObject collectible, EnumTool tool)
        {
            Collectible = collectible;
            Tool = tool;
            current = this;
        }

        public void Dispose() => current = previous;
    }
}
