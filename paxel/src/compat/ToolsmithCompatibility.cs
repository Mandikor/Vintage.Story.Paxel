using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using paxel.src.item;
using Vintagestory.API.Server;

namespace paxel.src.compat;

/// <summary>Handles Paxel head recovery and avoids duplicate gem drops on head breakage.</summary>
public sealed class ToolsmithCompatibility : ModSystem
{
    private Harmony? patcher;
    private Harmony? gemPatcher;

    /// <summary>Intercepts Toolsmith's resolved head before it transfers wear and returns the part.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("toolsmith")) return;
        try
        {
            var extensions = AccessTools.TypeByName("Toolsmith.Utils.ItemStackExtensions")
                ?? throw new TypeLoadException("Toolsmith.Utils.ItemStackExtensions");
            var getHead = AccessTools.DeclaredMethod(extensions, "GetToolhead", new[] { typeof(ItemStack) })
                ?? throw new MissingMethodException(extensions.FullName, "GetToolhead");
            patcher = new Harmony("paxel.compat.toolsmith");
            patcher.Patch(getHead, postfix: new HarmonyMethod(typeof(ToolsmithCompatibility), nameof(ResolveHead)));
        }
        catch (Exception exception)
        {
            api.Logger.Warning("Paxel Toolsmith head recovery unavailable: {0}", exception.Message);
        }

        if (!api.ModLoader.IsModEnabled("canjewelry")) return;
        try
        {
            var utility = AccessTools.TypeByName("Toolsmith.ToolTinkering.TinkeringUtility")
                ?? throw new TypeLoadException("Toolsmith.ToolTinkering.TinkeringUtility");
            var broken = AccessTools.DeclaredMethod(utility, "HandleBrokenTinkeredTool",
                new[] { typeof(IWorldAccessor), typeof(Vintagestory.API.Common.Entities.Entity), typeof(ItemSlot),
                    typeof(int), typeof(int), typeof(int), typeof(int), typeof(bool), typeof(bool) })
                ?? throw new MissingMethodException(utility.FullName, "HandleBrokenTinkeredTool");
            gemPatcher = new Harmony("paxel.compat.toolsmith.gems");
            gemPatcher.Patch(broken, transpiler: new HarmonyMethod(typeof(ToolsmithCompatibility), nameof(GuardGemDrops)));
        }
        catch (Exception exception)
        {
            api.Logger.Warning("Paxel Toolsmith gem recovery guard unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Checks at break time so CAN Jewelry can install its server hook in either mod load order.</summary>
    private static bool UseNativeGemDrops(ItemSlot slot, bool headBroke)
    {
        if (!headBroke || slot?.Itemstack?.Collectible is not ItemPaxel) return false;
        var destroy = AccessTools.Method(typeof(CollectibleObject), nameof(CollectibleObject.DestroyItem));
        return Harmony.GetPatchInfo(destroy)?.Prefixes.Any(patch =>
            patch.PatchMethod.Name == "Prefix_CollectibleObject_DestroyItem" &&
            patch.PatchMethod.DeclaringType?.FullName == "canjewelry.src.harmony.harmPatch") == true;
    }

    /// <summary>Skips only Toolsmith's extra roll. The caller still destroys the original socketed Paxel.</summary>
    private static IEnumerable<CodeInstruction> GuardGemDrops(IEnumerable<CodeInstruction> instructions,
        ILGenerator generator, MethodBase original)
    {
        var drop = AccessTools.DeclaredMethod(original.DeclaringType, "HandleGemDropsForJewelry",
            new[] { typeof(Vintagestory.API.Common.Entities.Entity), typeof(ItemStack) });
        var code = instructions.ToList();
        if (!original.IsStatic || drop == null || !drop.IsStatic || drop.ReturnType != typeof(void) ||
            code.Count(i => i.Calls(drop)) != 1)
            throw new InvalidOperationException("Unrecognized Toolsmith gem drop call.");

        foreach (var instruction in code)
        {
            if (!instruction.Calls(drop))
            {
                yield return instruction;
                continue;
            }

            var run = generator.DefineLabel();
            var done = generator.DefineLabel();
            yield return new CodeInstruction(OpCodes.Ldarg_2).MoveLabelsFrom(instruction);
            yield return new CodeInstruction(OpCodes.Ldarg_S, (byte)7);
            yield return CodeInstruction.Call(typeof(ToolsmithCompatibility), nameof(UseNativeGemDrops));
            yield return new CodeInstruction(OpCodes.Brfalse, run);
            // Both arguments to the skipped call (head and entity) are already on the stack.
            yield return new CodeInstruction(OpCodes.Pop);
            yield return new CodeInstruction(OpCodes.Pop);
            yield return new CodeInstruction(OpCodes.Br, done);
            yield return instruction.WithLabels(run);
            yield return new CodeInstruction(OpCodes.Nop).WithLabels(done);
        }
    }

    /// <summary>Replaces recipe ingredients mistaken for the finished head and preserves part attributes.</summary>
    private static void ResolveHead(ItemStack __0, ref ItemStack __result)
    {
        if (__0?.Collectible is not ItemPaxel paxel || __result?.Collectible?.Code is not { Domain: "game" } code)
            return;
        if (!code.Path.StartsWith("hoehead-", StringComparison.Ordinal) &&
            !code.Path.StartsWith("pickaxehead-", StringComparison.Ordinal)) return;
        if (paxel.ResolveToolsmithHead() is not { } head) return;

        __result = new ItemStack(head) { Attributes = __result.Attributes.Clone() };
        __0.Attributes.SetItemstack("tinkeredToolHead", __result.Clone());
    }

    /// <summary>Removes both optional Toolsmith hooks when the server shuts down.</summary>
    public override void Dispose()
    {
        gemPatcher?.UnpatchAll(gemPatcher.Id);
        patcher?.UnpatchAll(patcher.Id);
        base.Dispose();
    }
}
