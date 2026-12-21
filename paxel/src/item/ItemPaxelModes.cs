using System;
using System.Linq;
using System.Text;
using Vintagestory.API.Config;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;
using paxel.src.compat;
using paxel.src.config;

namespace paxel.src.item;

/// <summary>Implements mining mode selection, inventory hints, and pattern breaking for the Paxel.</summary>
public partial class ItemPaxel
{
    private SkillItem[]? miningModes;
    private (IPlayer Player, ItemStack Stack, BlockPos Position, int BlockId, int Durability,
        int Radius, int Limit, long ValidUntil, int Count)? veinTiming;
    private const string ModeKey = "paxelMiningMode";
    public static readonly string[] ModeNames = { "single", "column2", "column3", "area3", "checker", "vein" };

    /// <summary>Returns the active mining settings or defaults when none are cached.</summary>
    public static MiningModeConfig Settings(ICoreAPI api) =>
        api.ObjectCache.TryGetValue("paxel:mining-settings", out object? value) && value is MiningModeConfig settings
            ? settings : new MiningModeConfig();

    /// <summary>Returns the number of mining modes available for the given tool material.</summary>
    public static int AllowedModeCount(string? material) => material switch
    {
        "iron" or "meteoriciron" or "steel" => 6,
        "copper" or "tinbronze" or "bismuthbronze" or "blackbronze" or "gold" or "silver" => 5,
        _ => 3
    };

    /// <summary>Falls back to single-block mining when a mode is unavailable for the material.</summary>
    public static int RestrictMode(string? material, int mode) =>
        mode >= 0 && mode < AllowedModeCount(material) ? mode : 0;

    private string? PaxelMaterial => Variant?["material"] ?? Code?.Path.Replace("paxel-", "");

    /// <summary>Resolves the matching Paxel head independently of the handle material.</summary>
    internal Item? ResolveToolsmithHead()
    {
        string? material = PaxelMaterial;
        if (string.IsNullOrEmpty(material)) return null;
        if (material.StartsWith("bone-", StringComparison.Ordinal)) material = material[5..];
        return api.World.GetItem(new AssetLocation("paxel", "paxelhead-" + material));
    }

    /// <summary>Returns the saved mode after applying the feature toggle and material limits.</summary>
    public int MiningMode(ItemSlot slot) => Settings(api).Enabled
        ? RestrictMode(PaxelMaterial, slot?.Itemstack?.Attributes.GetInt(ModeKey) ?? 0) : 0;

    /// <summary>Applies the temporary single-block override to the saved mode.</summary>
    public int EffectiveMiningMode(ItemSlot slot, IPlayer? player) =>
        api.ModLoader.GetModSystem<paxel.src.system.SingleBlockOverrideSystem>()?.Held(player) == true ? 0 : MiningMode(slot);

    /// <summary>Scales breaking time with the square root of the eligible target count.</summary>
    private float PatternTimeMultiplier(IWorldAccessor world, IPlayer player, ItemSlot slot, ItemStack stack,
        BlockSelection selection, int mode)
    {
        var settings = Settings(api);
        if (mode != 5)
        {
            veinTiming = null;
            return MathF.Sqrt(Math.Max(1, MiningPatterns.Targets(world, player, slot, selection, mode, settings).Count));
        }

        BlockPos pos = selection.Position;
        int blockId = world.BlockAccessor.GetBlock(pos).Id;
        int durability = GetRemainingDurability(stack);
        long now = world.ElapsedMilliseconds;
        if (veinTiming is not { } cached || cached.Player != player || !ReferenceEquals(cached.Stack, stack) ||
            !cached.Position.Equals(pos) || cached.BlockId != blockId || cached.Durability != durability ||
            cached.Radius != settings.VeinRadius || cached.Limit != settings.VeinMaxBlocks || now >= cached.ValidUntil)
        {
            int count = MiningPatterns.Targets(world, player, slot, selection, mode, settings).Count;
            cached = (player, stack, pos.Copy(), blockId, durability, settings.VeinRadius, settings.VeinMaxBlocks, now + 500, count);
            veinTiming = cached;
        }
        return MathF.Sqrt(Math.Max(1, cached.Count));
    }

    /// <summary>Returns the saved mode for the game's tool mode interface.</summary>
    public override int GetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSelection) => MiningMode(slot);

    /// <summary>Appends the localized mining mode name to the item tooltip.</summary>
    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
    {
        base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
        if (dsc.Length > 0 && dsc[dsc.Length - 1] != '\n') dsc.AppendLine();
        string modeName = Lang.Get("paxel:mode-" + ModeNames[MiningMode(inSlot)]);
        dsc.AppendLine(Lang.Get("paxel:tooltip-miningmode", modeName));
    }

    /// <summary>Validates and saves the selected mode on the item stack, then marks the slot dirty.</summary>
    public override void SetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSelection, int toolMode)
    {
        if (slot?.Itemstack?.Collectible != this) return;
        slot.Itemstack.Attributes.SetInt(ModeKey, Settings(api).Enabled ? RestrictMode(PaxelMaterial, toolMode) : 0);
        slot.MarkDirty();
    }

    /// <summary>Builds and caches the localized mode choices and their icons when modes are enabled.</summary>
    public override SkillItem[]? GetToolModes(ItemSlot slot, IClientPlayer forPlayer, BlockSelection blockSel)
    {
        // The native F-key dialog treats null as unavailable; an empty array still opens it.
        if (!Settings(api).Enabled) return null;
        if (miningModes != null) return miningModes;
        miningModes = ModeNames.Take(AllowedModeCount(PaxelMaterial)).Select(name => new SkillItem
        {
            Code = new AssetLocation("paxel", "mode-" + name),
            Name = Lang.Get("paxel:mode-" + name)
        }).ToArray();
        if (api is ICoreClientAPI client)
            for (int i = 0; i < miningModes.Length; i++)
                miningModes[i].WithIcon(client, client.Gui.LoadSvgWithPadding(
                    new AssetLocation("paxel", "textures/icons/mode-" + ModeNames[i] + ".svg"), 48, 48, 4, ColorUtil.WhiteArgb));
        return miningModes;
    }

    /// <summary>Disposes cached mode icons and delegates the remaining cleanup to the base item.</summary>
    public override void OnUnloaded(ICoreAPI api)
    {
        if (miningModes != null) foreach (SkillItem mode in miningModes) mode.Dispose();
        miningModes = null;
        base.OnUnloaded(api);
    }

    /// <summary>Adds hints for selecting a mode and holding the single-block override key.</summary>
    public override WorldInteraction[] GetHeldInteractionHelp(ItemSlot inSlot)
    {
        WorldInteraction[] help = base.GetHeldInteractionHelp(inSlot);
        return Settings(api).Enabled
            ? help.Append(new WorldInteraction { ActionLangCode = "blockhelp-selecttoolmode", HotKeyCode = "toolmodeselect", MouseButton = EnumMouseButton.None })
                .Append(new WorldInteraction { ActionLangCode = "paxel:singleblock-hotkey", HotKeyCode = paxel.src.system.SingleBlockOverrideSystem.Hotkey, MouseButton = EnumMouseButton.None }).ToArray()
            : help;
    }

    /// <summary>Breaks eligible targets through the standard item hook on the server and updates their neighbors.</summary>
    private bool BreakPattern(IWorldAccessor world, Entity entity, ItemSlot slot, BlockSelection selection, float drops)
    {
        if (world.Side != EnumAppSide.Server) return true;
        if (entity is not EntityPlayer player || player.Player == null) return false;
        ItemStack? originalStack = slot.Itemstack;
        if (originalStack == null) return false;
        var targets = MiningPatterns.Targets(world, player.Player, slot, selection, EffectiveMiningMode(slot, player.Player), Settings(api));
        var levelUp = api.ModLoader.GetModSystem<LevelUpCompatibility>();
        var ardyn = ArdynExperience.ForAction(world, player.Player);
        var seraph = api.ModLoader.GetModSystem<SeraphLevelingCompatibility>();
        var journeyman = api.ModLoader.GetModSystem<JourneymanSkillsCompatibility>();
        var journeymanWork = api.ModLoader.GetModSystem<JourneymanWorkCompatibility>();
        var prosequor = api.ModLoader.GetModSystem<ProsequorCompatibility>();
        var serverPlayer = player.Player as IServerPlayer;
        string toolCode = originalStack.Collectible.Code.ToString();
        if (serverPlayer != null)
        {
            int rootBlockId = selection.Block?.Id ?? world.BlockAccessor.GetBlock(selection.Position).Id;
            seraph?.BeginPattern(serverPlayer, selection.Position, rootBlockId);
            journeyman?.SuppressAimedReport(serverPlayer, selection.Position, rootBlockId);
        }
        var changed = new List<Vintagestory.API.MathTools.BlockPos>();
        try
        {
            foreach (BlockPos pos in targets)
            {
                if (!ReferenceEquals(slot.Itemstack, originalStack)) break;
                Block block = world.BlockAccessor.GetBlock(pos);
                if (!MiningPatterns.CanBreak(world, player.Player, slot, pos, block)) continue;
                bool digging = ardyn?.IsDiggingTarget(block, pos) == true;
                var tool = ToolForMaterial(block.GetBlockMaterial(world.BlockAccessor, pos));
                using var fortunateTool = KrpgEnchantmentCompatibility.ForBlock(api, slot.Itemstack, tool);
                using var context = XSkillsCompatibility.ForBlock(slot, block, world, pos);
                using var ardynTool = ArdynWorkCompatibility.ForBlock(api, this, block);
                using var journeymanTool = JourneymanWorkCompatibility.ForBlock(api, this, tool);
                BlockSelection next = selection.Clone();
                next.Position = pos;
                next.Block = block;
                // Use the normal item hook once per block: drops, XP and durability stay native.
                bool success;
                bool removed;
                try
                {
                    float targetDrops = journeymanWork?.ApplyYield(player.Player, block, pos, tool, drops) ?? drops;
                    using var prosequorBlock = prosequor?.BeginBlock(world, player.Player, block, pos, tool);
                    success = base.OnBlockBrokenWith(world, entity, slot, next, targetDrops);
                    prosequorBlock?.Complete();
                }
                finally
                {
                    removed = world.BlockAccessor.GetBlock(pos).Id != block.Id;
                    if (removed) changed.Add(pos.Copy());
                }
                if (removed)
                {
                    levelUp?.OnPatternBlockBroken(player.Player, block);
                    if (digging) ardyn?.OnDiggingBlockBroken(player.Player, block);
                    if (serverPlayer != null)
                    {
                        seraph?.OnPatternBlockBroken(serverPlayer, toolCode, block.Id, next);
                        journeyman?.OnPatternBlockBroken(serverPlayer, block, next, tool);
                    }
                }
                if (!success) break;
            }
        }
        finally
        {
            MiningPatterns.UpdateNeighbours(world.BlockAccessor, changed);
        }
        return true;
    }
}
