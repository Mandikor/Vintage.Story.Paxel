using System;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using paxel.src.item;
using Vintagestory.API.Server;

namespace paxel.src.compat;

/// <summary>Preserves Paxel wear when CAN Jewelry changes the total durability bonus.</summary>
public sealed class CanJewelryCompatibility : ModSystem
{
    private Harmony? patcher;
    private const string FractionKey = "paxel:socketWearFraction";

    /// <summary>Installs both socket operations together, leaving CAN Jewelry optional.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("canjewelry")) return;
        try
        {
            var type = AccessTools.TypeByName("canjewelry.src.CB.EncrustableCB")
                ?? throw new TypeLoadException("canjewelry.src.CB.EncrustableCB");
            patcher = new Harmony("paxel.compat.canjewelry");
            foreach (string name in new[] { "TryToEncrustGemsIntoSockets", "TryExtractGem" })
            {
                var method = AccessTools.DeclaredMethod(type, name,
                    new[] { typeof(InventoryBase), typeof(ItemSlot), typeof(ItemSlot), typeof(int), typeof(IPlayer) })
                    ?? throw new MissingMethodException(type.FullName, name);
                patcher.Patch(method, transpiler: new HarmonyMethod(typeof(CanJewelryCompatibility), nameof(PreserveWear)));
            }
        }
        catch (Exception exception)
        {
            patcher?.UnpatchAll(patcher.Id);
            patcher = null;
            api.Logger.Warning("Paxel CAN Jewelry durability correction unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Captures wear before bonus scaling and corrects it before extraction damage or destruction.</summary>
    private static IEnumerable<CodeInstruction> PreserveWear(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        var code = instructions.ToList();
        int read = code.FindIndex(i => i.LoadsConstant("durability"));
        int finish = code.FindIndex(i => i.LoadsConstant("gembufftype"));
        if (read < 0 || finish <= read || !code.Skip(read).Take(finish - read).Any(i => i.LoadsConstant("candurability")))
            throw new InvalidOperationException("Unrecognized CAN Jewelry socket operation.");

        var wear = generator.DeclareLocal(typeof(Wear));
        // Insert after the key loads so branches to the original instructions still execute our calls.
        for (int i = 0; i < code.Count; i++)
        {
            yield return code[i];
            if (i == read)
            {
                yield return new CodeInstruction(OpCodes.Ldarg_1);
                yield return CodeInstruction.Call(typeof(CanJewelryCompatibility), nameof(Capture));
                yield return new CodeInstruction(OpCodes.Stloc, wear);
            }
            if (i == finish)
            {
                yield return new CodeInstruction(OpCodes.Ldarg_1);
                yield return new CodeInstruction(OpCodes.Ldloc, wear);
                yield return CodeInstruction.Call(typeof(CanJewelryCompatibility), nameof(Restore));
            }
        }
    }

    /// <summary>Stores the original head or vanilla tool condition for one socket operation.</summary>
    private readonly record struct Wear(ItemStack? Stack, int Remaining, int Maximum);

    /// <summary>Leaves uninitialized tools at their implicit full durability.</summary>
    private static Wear Capture(ItemSlot slot)
    {
        var stack = slot.Itemstack;
        if (stack?.Collectible is not ItemPaxel paxel || !stack.Attributes.HasAttribute("durability")) return default;
        int remaining = paxel.GetRemainingDurability(stack);
        int maximum = paxel.GetMaxDurability(stack);
        // Keep sub-point precision through socket swaps only while actual wear has not changed.
        var fraction = stack.Attributes.GetTreeAttribute(FractionKey);
        if (fraction != null && maximum > 0 && fraction.GetInt("maximum") > 0 &&
            fraction.GetInt("remaining") > 0 &&
            Scale(fraction.GetInt("remaining"), fraction.GetInt("maximum"), maximum) == remaining)
            return new Wear(stack, fraction.GetInt("remaining"), fraction.GetInt("maximum"));
        return new Wear(stack, Math.Min(remaining, maximum), maximum);
    }

    /// <summary>Uses the combined maximum once, without changing Toolsmith handle or binding wear.</summary>
    private static void Restore(ItemSlot slot, Wear before)
    {
        if (before.Stack is not { } stack || !ReferenceEquals(slot.Itemstack, stack) ||
            before.Maximum <= 0 || before.Remaining <= 0) return;
        int maximum = stack.Collectible.GetMaxDurability(stack);
        if (maximum <= 0) return;
        int remaining = Scale(before.Remaining, before.Maximum, maximum);
        if (stack.Attributes.GetInt("durability") != remaining)
            stack.Attributes.SetInt("durability", remaining);
        if ((long)remaining * before.Maximum == (long)before.Remaining * maximum)
            stack.Attributes.RemoveAttribute(FractionKey);
        else
        {
            var fraction = stack.Attributes.GetOrAddTreeAttribute(FractionKey);
            fraction.SetInt("remaining", before.Remaining);
            fraction.SetInt("maximum", before.Maximum);
        }
    }

    /// <summary>Rounds down to prevent repeated socket changes from generating durability.</summary>
    private static int Scale(int remaining, int previousMax, int newMax) =>
        (int)Math.Clamp((long)remaining * newMax / previousMax, 1L, newMax);

    /// <summary>Removes the socket hooks on server shutdown.</summary>
    public override void Dispose()
    {
        patcher?.UnpatchAll(patcher.Id);
        base.Dispose();
    }
}
