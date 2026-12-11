using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace paxel.src.compat;

/// <summary>Reports Paxel digging and felling through Ardyn's native work experience rules.</summary>
internal sealed class ArdynExperience
{
    private readonly Action<IPlayer, string, double, string, string> award;
    private readonly System.Func<BlockPos, bool> isNatural;
    private readonly System.Func<Block, bool> isDiggable;
    private readonly System.Func<Block, bool> isLog;
    private readonly System.Func<Block, bool> isFoliage;
    private readonly System.Func<Entity, string, int, int, (int Stacks, long Until)> workWindow;
    private readonly Action<Entity, string, int, int> startWorkWindow;
    internal FieldInfo? TreeWorkerField { get; }

    /// <summary>Binds to the active Ardyn script instead of retaining a script across reloads.</summary>
    private ArdynExperience(Type activities)
    {
        var rules = activities.Assembly.GetType("ArdynContent.ReviewedActivities.R", throwOnError: true)!;
        award = Bind<Action<IPlayer, string, double, string, string>>(rules, "WorkXP");
        isNatural = Bind<System.Func<BlockPos, bool>>(rules, "Natural");
        isDiggable = Bind<System.Func<Block, bool>>(activities, "Diggable");
        isLog = Bind<System.Func<Block, bool>>(activities, "Log");
        isFoliage = Bind<System.Func<Block, bool>>(activities, "Foliage");
        workWindow = Bind<System.Func<Entity, string, int, int, (int Stacks, long Until)>>(activities, "WorkWindow");
        startWorkWindow = Bind<Action<Entity, string, int, int>>(activities, "StartWorkWindow");
        var worker = AccessTools.DeclaredField(activities, "earthWorker");
        if (worker?.IsStatic == true && worker.FieldType == typeof(Entity))
            TreeWorkerField = worker;
    }

    /// <summary>Finds Ardyn's active server-side work hooks for a survival action.</summary>
    internal static ArdynExperience? ForAction(IWorldAccessor world, IPlayer? player)
    {
        if (world.Side != EnumAppSide.Server || player?.WorldData.CurrentGameMode != EnumGameMode.Survival ||
            !world.Api.ModLoader.IsModEnabled("ardynleveling")) return null;

        var method = AccessTools.DeclaredMethod(typeof(CollectibleObject), nameof(CollectibleObject.OnBlockBrokenWith));
        // Ardyn generates a Harmony wrapper in a separate assembly. Its state
        // parameter still refers to the actual script type for this world.
        var activities = Harmony.GetPatchInfo(method)?.Postfixes.Select(patch => patch.PatchMethod)
            .Where(patch => patch.Name == "EarthBreakEnd")
            .SelectMany(patch => patch.GetParameters())
            .Where(parameter => parameter.Name == "__state")
            .Select(parameter => parameter.ParameterType.DeclaringType)
            .FirstOrDefault(type => type?.FullName == "ArdynContent.ReviewedActivities.ReviewedActivities");
        if (activities == null)
        {
            if (world.Api.ObjectCache.TryAdd("paxel:ardyn-xp-hook-warning", true))
                world.Logger.Warning("Paxel Ardyn Leveling work XP unavailable: active earth break hook not found.");
            return null;
        }
        try
        {
            var experience = new ArdynExperience(activities);
            if (world.Api.ObjectCache.TryAdd("paxel:ardyn-xp-hook-bound", true))
                world.Logger.Notification("Paxel Ardyn Leveling work XP enabled for digging and tree felling.");
            return experience;
        }
        catch (Exception exception)
        {
            const string warningKey = "paxel:ardyn-xp-binding-warning";
            if (world.Api.ObjectCache.TryAdd(warningKey, true))
                world.Logger.Warning("Paxel Ardyn Leveling work XP unavailable: {0}", exception.Message);
            return null;
        }
    }

    /// <summary>Checks Ardyn's digging and placement rules before the block is removed.</summary>
    internal bool IsDiggingTarget(Block block, BlockPos position) =>
        // Ardyn already credits soil coatings through its native break hook.
        !(block is BlockFullCoating && block.BlockMaterial == EnumBlockMaterial.Soil) &&
        isDiggable(block) && isNatural(position);

    /// <summary>Gets Ardyn's progression event for natural logs and foliage before felling.</summary>
    internal string? TreeActivity(Block block, BlockPos position) =>
        !isNatural(position) ? null : isLog(block) ? "treeLog" : isFoliage(block) ? "treeFoliage" : null;

    /// <summary>Reports one successfully removed block with its original code and effective tool.</summary>
    internal void Award(IPlayer player, string activity, Block block, EnumTool tool) =>
        award(player, activity, 1, block.Code.ToString(), tool.ToString());

    /// <summary>Awards digging experience and advances Ardyn's digging rhythm for a removed block.</summary>
    internal void OnDiggingBlockBroken(IPlayer player, Block block)
    {
        Award(player, "diggerBlock", block, EnumTool.Shovel);
        AdvanceRhythm(player.Entity, "dig", 5, 10);
    }

    /// <summary>Advances Ardyn's native work window by one stack up to its configured limit.</summary>
    internal void AdvanceRhythm(Entity entity, string activity, int limit, int seconds)
    {
        var (stacks, _) = workWindow(entity, activity, limit, seconds);
        startWorkWindow(entity, activity, Math.Min(limit, stacks + 1), seconds);
    }

    /// <summary>Binds an Ardyn script method to its expected signature.</summary>
    private static T Bind<T>(Type type, string name) where T : Delegate =>
        (AccessTools.DeclaredMethod(type, name) ?? throw new MissingMethodException(type.FullName, name)).CreateDelegate<T>();
}
