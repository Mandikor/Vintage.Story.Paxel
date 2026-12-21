using System;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using paxel.src.item;
using Vintagestory.API.Server;

namespace paxel.src.compat;

/// <summary>Lets Fortunate classify the tool used for the current Paxel target.</summary>
public sealed class KrpgEnchantmentCompatibility : ModSystem
{
    private Harmony? patcher;
    [ThreadStatic] private static ToolScope? current;

    /// <summary>Redirects the tool lookup in KRPG's block drop bonus.</summary>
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

    /// <summary>Removes the optional Fortunate patch on shutdown.</summary>
    public override void Dispose()
    {
        patcher?.UnpatchAll(patcher.Id);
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
