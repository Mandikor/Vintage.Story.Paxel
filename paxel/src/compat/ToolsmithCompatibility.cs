using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using paxel.src.item;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace paxel.src.compat;

/// <summary>Integrates Paxel assembly, head recovery, and gem drops with Toolsmith.</summary>
public sealed class ToolsmithCompatibility : ModSystem
{
    private Harmony? patcher;
    private Harmony? gemPatcher;

    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("toolsmith")) return;
        patcher = new Harmony("paxel.compat.toolsmith");
        try
        {
            var extensions = AccessTools.TypeByName("Toolsmith.Utils.ItemStackExtensions")
                ?? throw new TypeLoadException("Toolsmith.Utils.ItemStackExtensions");
            var getHead = AccessTools.DeclaredMethod(extensions, "GetToolhead", new[] { typeof(ItemStack) })
                ?? throw new MissingMethodException(extensions.FullName, "GetToolhead");
            patcher.Patch(getHead, postfix: new HarmonyMethod(typeof(ToolsmithCompatibility), nameof(ResolveHead)));
        }
        catch (Exception exception)
        {
            api.Logger.Warning("Paxel Toolsmith head recovery unavailable: {0}", exception.Message);
        }

        try
        {
            var utility = AccessTools.TypeByName("Toolsmith.ToolTinkering.TinkeringUtility")
                ?? throw new TypeLoadException("Toolsmith.ToolTinkering.TinkeringUtility");
            var assemble = AccessTools.DeclaredMethod(utility, "AssembleFullTool",
                new[] { typeof(ItemSlot), typeof(EntityAgent), typeof(BlockSelection) })
                ?? throw new MissingMethodException(utility.FullName, "AssembleFullTool");
            var assembleAtWorkbench = AccessTools.DeclaredMethod(utility, "TryCraftToolFromSlots",
                new[] { typeof(ItemSlot[]), typeof(IWorldAccessor), typeof(BlockSelection) })
                ?? throw new MissingMethodException(utility.FullName, "TryCraftToolFromSlots");
            patcher.Patch(assemble, transpiler: new HarmonyMethod(typeof(ToolsmithCompatibility), nameof(SelectBoneRecipe)));
            patcher.Patch(assembleAtWorkbench, transpiler: new HarmonyMethod(typeof(ToolsmithCompatibility), nameof(SelectBoneRecipe)));
        }
        catch (Exception exception)
        {
            api.Logger.Warning("Paxel Toolsmith bone handle assembly unavailable: {0}", exception.Message);
        }

        try
        {
            var renderer = AccessTools.TypeByName("Toolsmith.Client.MultiPartRenderingHelpers")
                ?? throw new TypeLoadException("Toolsmith.Client.MultiPartRenderingHelpers");
            var buildBundle = AccessTools.DeclaredMethod(renderer, "BuildToolRenderFromHeadAndHandle",
                new[] { typeof(ItemStack), typeof(ItemStack), typeof(ItemStack), typeof(string), typeof(string) })
                ?? throw new MissingMethodException(renderer.FullName, "BuildToolRenderFromHeadAndHandle");
            patcher.Patch(buildBundle, postfix: new HarmonyMethod(typeof(ToolsmithCompatibility), nameof(SetBundleHandleShape)));
        }
        catch (Exception exception)
        {
            api.Logger.Warning("Paxel Toolsmith bundle rendering unavailable: {0}", exception.Message);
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

    private static void SetBundleHandleShape(ItemStack __0, ItemStack __1, ItemStack __2)
    {
        if (__0.Collectible.Code.ToString() != "toolsmith:tinkertoolparts" ||
            __1.Collectible.Code is not { Domain: "paxel" } headCode ||
            !headCode.Path.StartsWith("paxelhead-", StringComparison.Ordinal))
            return;

        string? texture = __2.Collectible.Code.ToString() switch
        {
            "game:stick" => "game:item/tool/handle",
            "game:bone" => "game:block/creature/bone-yellow",
            _ => null
        };
        var renderParts = __0.Attributes.GetTreeAttribute("modularMultiPartRenderData");
        var handle = renderParts?.GetTreeAttribute("handle");
        var part = handle?.GetTreeAttribute("modularPartRenderData");
        if (renderParts == null || handle == null || part == null) return;

        if (texture != null)
        {
            // Toolsmith's generic stick and bone shape paths do not exist. Keep the
            // generic bundle flag so the finished Paxel still uses its native model.
            part.SetString("partShapeIndex", "paxel:shapes/item/tool/paxel/toolsmith-bundle-handle");
            part.RemoveAttribute("shapeOverrideAppendTag");
            part.GetOrAddTreeAttribute("partTextures").SetString("handle", texture);
        }

        if (__1.Item.Shape.Base.Path.Contains("paxelhead-stone", StringComparison.Ordinal)) return;

        // The socket on both metal head shapes is at X=5.3 in shape units.
        // Translate each shaft by its tip position and carry its grip with it.
        float shaftTip = part.GetString("partShapeIndex") switch
        {
            "paxel:shapes/item/tool/paxel/toolsmith-bundle-handle" => 15.8f,
            "toolsmith:shapes/item/parts/handles/crude/handle" => 12.5f,
            "toolsmith:shapes/item/parts/handles/regular/handle" => 14.5f,
            "toolsmith:shapes/item/parts/handles/fine/handle" => 15.5f,
            _ => 0
        };
        if (shaftTip == 0) return;

        float offsetX = (5.3f - shaftTip) / 16;
        float offsetZ = texture != null ? -.6f / 16 : -.1f / 16;
        handle.SetFloat("partOffsetX", offsetX);
        handle.SetFloat("partOffsetZ", offsetZ);
        var grip = renderParts.GetTreeAttribute("grip");
        grip?.SetFloat("partOffsetX", offsetX);
        grip?.SetFloat("partOffsetZ", offsetZ);
    }

    private static IEnumerable<CodeInstruction> SelectBoneRecipe(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var lookup = AccessTools.Method(typeof(Dictionary<string, CollectibleObject>), "TryGetValue");
        var code = instructions.ToList();
        if (code.Count(instruction => instruction.Calls(lookup)) != 1)
            throw new InvalidOperationException($"Unrecognized Toolsmith recipe lookup in {original.Name}.");

        bool inHand = original.Name == "AssembleFullTool";
        foreach (var instruction in code)
        {
            if (!instruction.Calls(lookup))
            {
                yield return instruction;
                continue;
            }

            yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
            if (inHand) yield return new CodeInstruction(OpCodes.Ldarg_1);
            yield return CodeInstruction.Call(typeof(ToolsmithCompatibility),
                inHand ? nameof(TryGetInHandRecipe) : nameof(TryGetWorkbenchRecipe));
        }
    }

    private static bool TryGetInHandRecipe(Dictionary<string, CollectibleObject> recipes, string headCode,
        out CollectibleObject? tool, ItemSlot bundleSlot, EntityAgent byEntity)
    {
        if (GetBonePaxel(recipes, headCode) is { } boneTool &&
            bundleSlot.Itemstack?.Attributes.GetItemstack("tinkeredToolHandle") is { } handle &&
            handle.ResolveBlockOrItem(byEntity.World) && IsBoneHandle(handle))
        {
            tool = boneTool;
            return true;
        }

        return recipes.TryGetValue(headCode, out tool);
    }

    private static bool TryGetWorkbenchRecipe(Dictionary<string, CollectibleObject> recipes, string headCode,
        out CollectibleObject? tool, ItemSlot[] slots)
    {
        // Toolsmith has already accepted the slots as a head, handle, and optional binding.
        if (GetBonePaxel(recipes, headCode) is { } boneTool && slots.Any(slot => IsBoneHandle(slot.Itemstack)))
        {
            tool = boneTool;
            return true;
        }

        return recipes.TryGetValue(headCode, out tool);
    }

    private static bool IsBoneHandle(ItemStack? stack) =>
        stack?.Collectible?.Code is { Domain: "game", Path: "bone" };

    private static ItemPaxel? GetBonePaxel(Dictionary<string, CollectibleObject> recipes, string headCode)
    {
        const string paxelHeadPrefix = "paxel:paxelhead-";
        // Toolsmith registers bone recipes with a suffix on the head key.
        if (headCode.StartsWith(paxelHeadPrefix, StringComparison.Ordinal) &&
            recipes.TryGetValue(headCode + "-bone", out var boneTool) &&
            boneTool is ItemPaxel paxel &&
            paxel.Code.ToString() == "paxel:paxel-bone-" + headCode[paxelHeadPrefix.Length..])
            return paxel;

        return null;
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
