using System;
using System.Linq;
using System.Text;
using Vintagestory.API.Config;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;
using paxelvanilla.src.compat;
using paxelvanilla.src.config;

namespace paxelvanilla.src.item;

public partial class ItemPaxelMT
{
    private SkillItem[]? miningModes;
    private const string ModeKey = "paxelMiningMode";
    public static readonly string[] ModeNames = { "single", "column2", "column3", "area3", "checker", "vein" };

    public static MiningModeConfig Settings(ICoreAPI api) =>
        api.ObjectCache.TryGetValue("paxelvanilla:mining-settings", out object? value) && value is MiningModeConfig settings
            ? settings : new MiningModeConfig();

    public static int AllowedModeCount(string? material) => material switch
    {
        "iron" or "meteoriciron" or "steel" => 6,
        "copper" or "tinbronze" or "bismuthbronze" or "blackbronze" or "gold" or "silver" => 5,
        _ => 3
    };

    public static int RestrictMode(string? material, int mode) =>
        mode >= 0 && mode < AllowedModeCount(material) ? mode : 0;

    private string? PaxelMaterial => Variant?["material"] ?? Code?.Path.Replace("paxel-", "");

    public int MiningMode(ItemSlot slot) => Settings(api).Enabled
        ? RestrictMode(PaxelMaterial, slot?.Itemstack?.Attributes.GetInt(ModeKey) ?? 0) : 0;

    public int EffectiveMiningMode(ItemSlot slot, IPlayer? player) =>
        api.ModLoader.GetModSystem<paxelvanilla.src.system.SingleBlockOverrideSystem>()?.Held(player) == true ? 0 : MiningMode(slot);

    public override int GetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSelection) => MiningMode(slot);

    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
    {
        base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
        if (dsc.Length > 0 && dsc[dsc.Length - 1] != '\n') dsc.AppendLine();
        string modeName = Lang.Get("paxelvanilla:mode-" + ModeNames[MiningMode(inSlot)]);
        dsc.AppendLine(Lang.Get("paxelvanilla:tooltip-miningmode", modeName));
    }

    public override void SetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSelection, int toolMode)
    {
        if (slot?.Itemstack?.Collectible != this) return;
        slot.Itemstack.Attributes.SetInt(ModeKey, Settings(api).Enabled ? RestrictMode(PaxelMaterial, toolMode) : 0);
        slot.MarkDirty();
    }

    public override SkillItem[]? GetToolModes(ItemSlot slot, IClientPlayer forPlayer, BlockSelection blockSel)
    {
        // The native F-key dialog treats null as unavailable; an empty array still opens it.
        if (!Settings(api).Enabled) return null;
        if (miningModes != null) return miningModes;
        miningModes = ModeNames.Take(AllowedModeCount(PaxelMaterial)).Select(name => new SkillItem
        {
            Code = new AssetLocation("paxelvanilla", "mode-" + name),
            Name = Lang.Get("paxelvanilla:mode-" + name)
        }).ToArray();
        if (api is ICoreClientAPI client)
            for (int i = 0; i < miningModes.Length; i++)
                miningModes[i].WithIcon(client, client.Gui.LoadSvgWithPadding(
                    new AssetLocation("paxelvanilla", "textures/icons/mode-" + ModeNames[i] + ".svg"), 48, 48, 4, ColorUtil.WhiteArgb));
        return miningModes;
    }

    public override void OnUnloaded(ICoreAPI api)
    {
        if (miningModes != null) foreach (SkillItem mode in miningModes) mode.Dispose();
        miningModes = null;
        base.OnUnloaded(api);
    }

    public override WorldInteraction[] GetHeldInteractionHelp(ItemSlot inSlot)
    {
        WorldInteraction[] help = base.GetHeldInteractionHelp(inSlot);
        return Settings(api).Enabled
            ? help.Append(new WorldInteraction { ActionLangCode = "blockhelp-selecttoolmode", HotKeyCode = "toolmodeselect", MouseButton = EnumMouseButton.None })
                .Append(new WorldInteraction { ActionLangCode = "paxelvanilla:singleblock-hotkey", HotKeyCode = paxelvanilla.src.system.SingleBlockOverrideSystem.Hotkey, MouseButton = EnumMouseButton.None }).ToArray()
            : help;
    }

    private bool BreakPattern(IWorldAccessor world, Entity entity, ItemSlot slot, BlockSelection selection, float drops)
    {
        if (world.Side != EnumAppSide.Server) return true;
        if (entity is not EntityPlayer player || player.Player == null) return false;
        ItemStack? originalStack = slot.Itemstack;
        if (originalStack == null) return false;
        var targets = MiningPatterns.Targets(world, player.Player, slot, selection, EffectiveMiningMode(slot, player.Player), Settings(api));
        var changed = new List<Vintagestory.API.MathTools.BlockPos>();
        try
        {
            foreach (BlockPos pos in targets)
            {
                if (!ReferenceEquals(slot.Itemstack, originalStack)) break;
                Block block = world.BlockAccessor.GetBlock(pos);
                if (!MiningPatterns.CanBreak(world, player.Player, slot, pos, block)) continue;
                using var context = XSkillsCompatibility.ForBlock(slot, block, world, pos);
                BlockSelection next = selection.Clone();
                next.Position = pos;
                next.Block = block;
                // Use the normal item hook once per block: drops, XP and durability stay native.
                bool success;
                try
                {
                    success = base.OnBlockBrokenWith(world, entity, slot, next, drops);
                }
                finally
                {
                    if (world.BlockAccessor.GetBlock(pos).Id != block.Id) changed.Add(pos.Copy());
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
