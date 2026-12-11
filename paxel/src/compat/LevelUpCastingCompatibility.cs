using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using paxel.src.block;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace paxel.src.compat;

/// <summary>Awards Level UP smithing experience for Paxel heads extracted from placed molds.</summary>
public sealed class LevelUpCastingCompatibility : ModSystem
{
    private const string PatchId = "paxel.compat.levelup.casting";
    private const string MoldFramePatchId = "moldframe.compat.levelup.standalone-casting";
    private const ulong DefaultExperience = 10;
    private static readonly MethodInfo TakeContents = AccessTools.DeclaredMethod(typeof(BlockEntityToolMold), "TryTakeContents");
    private System.Func<IPlayer, ItemStack, ItemStack>? calculate;
    private Action<IPlayer, string, ulong>? award;
    private FieldInfo? enabled;
    private FieldInfo? catalog;
    private Harmony? patcher;

    /// <summary>Binds native Level UP XP rules and hooks right-click extraction on the server.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("levelup")) return;
        try
        {
            var smithing = AccessTools.TypeByName("LevelUP.Server.LevelSmithing")
                ?? throw new TypeLoadException("LevelUP.Server.LevelSmithing");
            var config = smithing.Assembly.GetType("LevelUP.Configuration", throwOnError: true)!;
            var experience = smithing.Assembly.GetType("LevelUP.Server.Experience", throwOnError: true)!;
            var flag = AccessTools.DeclaredField(config, "enableLevelSmithing");
            var rules = AccessTools.DeclaredField(config, "expPerCraftSmithing");
            if (flag?.FieldType != typeof(bool) || rules == null ||
                !typeof(IDictionary<string, int>).IsAssignableFrom(rules.FieldType))
                throw new InvalidOperationException("Unsupported Level UP smithing settings.");

            calculate = AccessTools.DeclaredMethod(smithing, "ExecuteSmithItemCraftedCalculations",
                new[] { typeof(IPlayer), typeof(ItemStack) }).CreateDelegate<System.Func<IPlayer, ItemStack, ItemStack>>();
            award = AccessTools.DeclaredMethod(experience, "IncreaseExperience",
                new[] { typeof(IPlayer), typeof(string), typeof(ulong) }).CreateDelegate<Action<IPlayer, string, ulong>>();
            enabled = flag;
            catalog = rules;
            patcher = new Harmony(PatchId);
            patcher.Patch(TakeContents,
                transpiler: new HarmonyMethod(typeof(LevelUpCastingCompatibility), nameof(HookCollectedCasts)));
        }
        catch (Exception exception)
        {
            Dispose();
            api.Logger.Warning("Paxel Level UP casting XP unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Processes the stacks resolved by native collection before they are given to the player.</summary>
    private static IEnumerable<CodeInstruction> HookCollectedCasts(IEnumerable<CodeInstruction> instructions)
    {
        var getCasts = AccessTools.DeclaredMethod(typeof(BlockEntityToolMold), nameof(BlockEntityToolMold.GetStateAwareMoldedStacks));
        var process = AccessTools.DeclaredMethod(typeof(LevelUpCastingCompatibility), nameof(OnCollectedCasts));
        int matches = 0;
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (!instruction.Calls(getCasts)) continue;
            matches++;
            yield return new CodeInstruction(OpCodes.Dup);
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return new CodeInstruction(OpCodes.Ldarg_1);
            yield return new CodeInstruction(OpCodes.Call, process);
        }
        if (matches != 1) throw new InvalidOperationException("Unsupported native tool mold collection method.");
    }

    /// <summary>Leaves framed casts and collections already processed by Mold Frame to that integration.</summary>
    private static void OnCollectedCasts(ItemStack[]? casts, BlockEntityToolMold mold, IPlayer player)
    {
        if (casts == null || mold.Api.Side != EnumAppSide.Server || mold.Block is not BlockPaxelToolMold ||
            !ReferenceEquals(mold.Api.World.BlockAccessor.GetBlockEntity(mold.Pos), mold) ||
            Harmony.GetPatchInfo(TakeContents)?.Transpilers.Any(patch => patch.owner == MoldFramePatchId) == true)
            return;

        mold.Api.ModLoader.GetModSystem<LevelUpCastingCompatibility>()?.AwardCasts(player, casts, mold.Api.Logger);
    }

    /// <summary>Checks whether a survival player can earn Level UP smithing XP.</summary>
    internal bool CanAward(IPlayer? player) =>
        player?.WorldData.CurrentGameMode == EnumGameMode.Survival && enabled?.GetValue(null) is true;

    /// <summary>Awards native configured XP or the same default used by Mold Frame.</summary>
    internal void AwardCasts(IPlayer player, IEnumerable<ItemStack> casts, ILogger logger)
    {
        if (!CanAward(player) || calculate == null || award == null ||
            catalog?.GetValue(null) is not IDictionary<string, int> rules) return;

        try
        {
            foreach (var cast in casts)
            {
                var code = cast.Collectible.Code;
                if (cast.StackSize <= 0 || code.Domain != "paxel" ||
                    !code.Path.StartsWith("paxelhead-", StringComparison.Ordinal)) continue;
                if (rules.Keys.Any(pattern => MatchesCode(pattern, code.ToString())))
                    calculate(player, cast.Clone()); // Keep the actual output unchanged by Level UP's item bonuses.
                else
                    award(player, "Smithing", DefaultExperience * (ulong)cast.StackSize);
            }
        }
        catch (Exception exception)
        {
            enabled = null;
            logger.Warning("Paxel Level UP casting XP disabled after an error: {0}", exception.Message);
        }
    }

    /// <summary>Matches Level UP's exact and wildcard smithing catalog entries.</summary>
    private static bool MatchesCode(string pattern, string code) =>
        pattern.EndsWith(code, StringComparison.Ordinal) ||
        (pattern.Contains('*') && code.Contains(pattern.Split('?')[pattern.Contains('?') ? 1 : 0]
            .Replace("*", ""), StringComparison.Ordinal));

    /// <summary>Removes the collection hook when the server session ends.</summary>
    public override void Dispose()
    {
        patcher?.UnpatchAll(PatchId);
        patcher = null;
        enabled = null;
        base.Dispose();
    }
}
