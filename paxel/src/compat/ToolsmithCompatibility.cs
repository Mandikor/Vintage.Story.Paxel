using System;
using HarmonyLib;
using paxel.src.item;
using Vintagestory.API.Server;

namespace paxel.src.compat;

/// <summary>Restores the correct head for Paxels assembled outside Toolsmith.</summary>
public sealed class ToolsmithCompatibility : ModSystem
{
    private Harmony? patcher;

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

    /// <summary>Removes the optional head lookup patch when the server shuts down.</summary>
    public override void Dispose()
    {
        patcher?.UnpatchAll(patcher.Id);
        base.Dispose();
    }
}
