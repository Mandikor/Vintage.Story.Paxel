using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Server;
using paxel.src.item;

namespace paxel.src.compat;

/// <summary>Extends Level UP's server-side XP rules to Paxel patterns and tree felling.</summary>
public sealed class LevelUpCompatibility : ModSystem
{
    private const string PatchId = "paxel.compat.levelup";
    private Harmony? patcher;
    private ToolExperience? axe;
    private ToolExperience? pickaxe;
    private ToolExperience? shovel;
    private FieldInfo? oreExperience;
    private Action<IPlayer, string, ulong>? awardExperience;
    private Action<IPlayer, string, string>? awardActivity;

    /// <summary>Resolves the optional Level UP hooks and redirects XP for Paxel patterns.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("levelup")) return;
        try
        {
            var experience = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("LevelUP.Server.Experience"))
                .FirstOrDefault(type => type != null) ?? throw new TypeLoadException("LevelUP.Server.Experience");
            var config = experience.Assembly.GetType("LevelUP.Configuration", throwOnError: true)!;
            axe = new ToolExperience(config, "Axe");
            pickaxe = new ToolExperience(config, "Pickaxe");
            shovel = new ToolExperience(config, "Shovel");
            oreExperience = AccessTools.Field(config, "oresExpPickaxe")
                ?? throw new MissingFieldException(config.FullName, "oresExpPickaxe");
            if (!typeof(IDictionary<string, int>).IsAssignableFrom(oreExperience.FieldType))
                throw new InvalidOperationException("Unsupported Level UP ore XP catalog.");

            var award = BindAward<ulong>(experience);
            var activity = BindAward<string>(experience);
            var handlers = new[] { axe, pickaxe, shovel }.Select(tool =>
            {
                var type = experience.Assembly.GetType("LevelUP.Server.Level" + tool.Name, throwOnError: true)!;
                return AccessTools.DeclaredMethod(type, "OnBreakBlock", new[]
                {
                    typeof(IServerPlayer), typeof(BlockSelection), typeof(float).MakeByRefType(), typeof(EnumHandling).MakeByRefType()
                }) ?? throw new MissingMethodException(type.FullName, "OnBreakBlock");
            }).ToArray();

            patcher = new Harmony(PatchId);
            var prefix = new HarmonyMethod(typeof(LevelUpCompatibility), nameof(AllowNativeBreakExperience))
            {
                priority = Priority.First
            };
            foreach (var handler in handlers) patcher.Patch(handler, prefix: prefix);
            awardExperience = award;
            awardActivity = activity;
            api.Logger.Notification("Paxel Level UP compatibility enabled for pattern XP and tree felling.");
        }
        catch (Exception exception)
        {
            Dispose();
            api.Logger.Warning("Paxel Level UP compatibility unavailable: {0}", exception.Message);
        }
    }

    /// <summary>Binds the native XP method for a numeric amount or a named activity.</summary>
    private static Action<IPlayer, string, T> BindAward<T>(Type experience)
    {
        var method = AccessTools.DeclaredMethod(experience, "IncreaseExperience", new[] { typeof(IPlayer), typeof(string), typeof(T) })
            ?? throw new MissingMethodException(experience.FullName, "IncreaseExperience");
        return method.CreateDelegate<Action<IPlayer, string, T>>();
    }

    /// <summary>Lets native handlers award XP except when Paxel processes each pattern target itself.</summary>
    private static bool AllowNativeBreakExperience(IServerPlayer player, BlockSelection breakedBlock)
    {
        ItemSlot slot = player.InventoryManager.ActiveHotbarSlot;
        return slot?.Itemstack?.Collectible is not ItemPaxel paxel || breakedBlock?.Block == null ||
            MiningPatterns.IsNaturalTrunk(breakedBlock.Block) || paxel.EffectiveMiningMode(slot, player) == 0;
    }

    /// <summary>Awards the configured skill XP for a block successfully removed by a pattern.</summary>
    internal void OnPatternBlockBroken(IPlayer player, Block block)
    {
        if (awardExperience == null) return;
        var tool = block.BlockMaterial switch
        {
            EnumBlockMaterial.Wood => axe,
            EnumBlockMaterial.Stone or EnumBlockMaterial.Ore => pickaxe,
            EnumBlockMaterial.Soil or EnumBlockMaterial.Gravel or EnumBlockMaterial.Sand or EnumBlockMaterial.Snow => shovel,
            _ => null
        };
        if (tool?.Enabled != true) return;
        int amount = tool.Amount;
        if (tool == pickaxe && oreExperience?.GetValue(null) is IDictionary<string, int> ores &&
            ores.TryGetValue(block.Code.ToString(), out int configured))
            amount = configured;
        if (amount > 0) awardExperience(player, tool.Name, (ulong)amount);
    }

    /// <summary>Awards Level UP's configured tree-felling bonus once after a successful fell.</summary>
    internal void OnTreeFelled(IPlayer player)
    {
        if (axe?.Enabled == true) awardActivity?.Invoke(player, axe.Name, "TreeBreak");
    }

    /// <summary>Restores native XP handlers when the server session ends.</summary>
    public override void Dispose()
    {
        awardExperience = null;
        awardActivity = null;
        patcher?.UnpatchAll(PatchId);
        patcher = null;
        base.Dispose();
    }

    /// <summary>Reads the current Level UP settings for one tool skill.</summary>
    private sealed class ToolExperience
    {
        private readonly FieldInfo enabled;
        private readonly Func<int> amount;

        internal string Name { get; }
        internal bool Enabled => enabled.GetValue(null) is true;
        internal int Amount => amount();

        /// <summary>Resolves the enable flag and per-block XP getter for the requested tool skill.</summary>
        internal ToolExperience(Type config, string name)
        {
            Name = name;
            enabled = AccessTools.Field(config, "enableLevel" + name)
                ?? throw new MissingFieldException(config.FullName, "enableLevel" + name);
            var getter = AccessTools.PropertyGetter(config, "ExpPerBreaking" + name)
                ?? throw new MissingMemberException(config.FullName, "ExpPerBreaking" + name);
            if (enabled.FieldType != typeof(bool) || getter.ReturnType != typeof(int))
                throw new InvalidOperationException("Unsupported Level UP configuration for " + name + ".");
            amount = getter.CreateDelegate<Func<int>>();
        }
    }
}
