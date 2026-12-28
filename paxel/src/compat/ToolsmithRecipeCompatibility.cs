using System;
using HarmonyLib;
using paxel.src.item;

namespace paxel.src.compat;

public sealed class ToolsmithRecipeCompatibility : ModSystem
{
    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    // Toolsmith 1.2.20 registers and generates its recipes at order 1.0.
    public override double ExecuteOrder() => 1.1;

    public override void AssetsFinalize(ICoreAPI api)
    {
        if (!api.ModLoader.IsModEnabled("toolsmith")) return;

        var registrar = AccessTools.TypeByName("Toolsmith.RecipeRegisterModSystem");
        var recipeMap = registrar == null ? null : AccessTools.DeclaredField(registrar, "TinkerToolGridRecipes");
        if (recipeMap?.GetValue(null) is not Dictionary<string, CollectibleObject> toolRecipes)
        {
            api.Logger.Warning("Paxel Toolsmith recipe integration unavailable: recipe map missing.");
            return;
        }

        // Keep the original recipes available until Toolsmith has registered the heads.
        // Filter the actual server recipe list before the game sends it to clients.
        int removed = api.World.GridRecipes.RemoveAll(recipe =>
        {
            if (!ShouldRemove(recipe, toolRecipes)) return false;

            // Resolving a recipe also indexes it for matching. A removed recipe
            // can still be found in that index, where disabled recipes are skipped.
            recipe.Enabled = false;
            return true;
        });
        api.Logger.Debug("Paxel removed {0} grid assembly recipes after Toolsmith registration.", removed);
    }

    private static bool ShouldRemove(GridRecipe recipe, Dictionary<string, CollectibleObject> toolRecipes)
    {
        if (recipe.Output?.ResolvedItemStack?.Collectible is not ItemPaxel paxel) return false;

        string material = paxel.Variant["material"];
        bool bonePaxel = material.StartsWith("bone-", StringComparison.Ordinal);
        string headCode = "paxel:paxelhead-" + (bonePaxel ? material[5..] : material);
        string recipeKey = bonePaxel ? headCode + "-bone" : headCode;
        if (!toolRecipes.TryGetValue(recipeKey, out var output) || output != paxel) return false;

        if (recipe.Output.RecipeAttributes?["applyquenchablebuffs"].AsBool() != true ||
            recipe.Ingredients is not { Count: 3 } parts ||
            !parts.TryGetValue("h", out var head) ||
            !parts.TryGetValue("r", out var handle) ||
            !parts.ContainsKey("b"))
            return true;

        if (head.Code?.ToString() != headCode) return true;

        // Toolsmith creates both variants for each handle. A bone assembly takes
        // only a bone, and stone heads with a bone variant use it for that handle.
        bool boneHandle = handle.Code is { Domain: "game", Path: "bone" };
        if (bonePaxel) return !boneHandle;
        return boneHandle && toolRecipes.TryGetValue(headCode + "-bone", out var boneOutput) &&
            boneOutput is ItemPaxel && boneOutput.Code.Path == "paxel-bone-" + material;
    }
}
