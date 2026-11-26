using System;
using System.Linq;
using ProtoBuf;
using Vintagestory.API.Server;
using Vintagestory.API.MathTools;
using paxelvanilla.src.config;
using paxelvanilla.src.item;

namespace paxelvanilla.src.system;

[ProtoContract] public class MiningSettingsRequest { }

public sealed class MiningModeSystem : ModSystem
{
    private const string Channel = "paxelvanilla:mining";
    private const int HighlightSlot = 1734182;
    private ICoreClientAPI? client;
    private IClientNetworkChannel? channel;
    private long listener;
    private bool highlighted;
    private long nextVeinScan;
    private string? lastTarget;

    public override void StartServerSide(ICoreServerAPI api)
    {
        var network = api.Network.RegisterChannel(Channel)
            .RegisterMessageType<MiningSettingsRequest>().RegisterMessageType<MiningModeConfig>();
        network.SetMessageHandler<MiningSettingsRequest>((player, _) => network.SendPacket(ItemPaxelMT.Settings(api), player));
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        client = api;
        // Retain the local preview preference; gameplay limits always come from the server.
        bool localPreview = ItemPaxelMT.Settings(api).HighlightEnabled;
        channel = api.Network.RegisterChannel(Channel)
            .RegisterMessageType<MiningSettingsRequest>().RegisterMessageType<MiningModeConfig>()
            .SetMessageHandler<MiningModeConfig>(settings =>
            {
                var normalized = new MiningModeConfig(settings);
                normalized.HighlightEnabled &= localPreview;
                api.ObjectCache["paxelvanilla:mining-settings"] = normalized;
                lastTarget = null;
            });
        api.Event.LevelFinalize += RequestSettings;
        api.Event.LeaveWorld += Clear;
        listener = api.Event.RegisterGameTickListener(Preview, 150);
    }

    private void RequestSettings() => channel?.SendPacket(new MiningSettingsRequest());

    private void Preview(float dt)
    {
        if (client == null) return;
        var player = client.World.Player;
        ItemSlot? slot = player?.InventoryManager.ActiveHotbarSlot;
        BlockSelection? selection = player?.CurrentBlockSelection;
        var settings = ItemPaxelMT.Settings(client);
        if (player == null || slot?.Itemstack?.Collectible is not ItemPaxelMT paxel || selection?.Position == null || !settings.Enabled || !settings.HighlightEnabled)
        { Clear(); return; }
        int mode = paxel.EffectiveMiningMode(slot, player);
        if (mode == 0) { Clear(); return; }
        string target = $"{selection.Position}:{selection.Face?.Index}:{mode}:{Math.Round(player.Entity.Pos.Yaw / (Math.PI / 2))}";
        if (target == lastTarget && mode == 5 && client.World.ElapsedMilliseconds < nextVeinScan) return;
        // Bounded scan: at most twice a second for veins, including world changes at the same target.
        var blocks = MiningPatterns.Targets(client.World, player, slot, selection, mode, settings);
        client.World.HighlightBlocks(player, HighlightSlot, blocks,
            blocks.Select(_ => ColorUtil.ToRgba(100, 80, 210, 255)).ToList(),
            EnumHighlightBlocksMode.Absolute, EnumHighlightShape.Arbitrary, 1.01f);
        highlighted = true;
        lastTarget = target;
        nextVeinScan = client.World.ElapsedMilliseconds + 500;
    }

    private void Clear()
    {
        if (highlighted && client?.World.Player != null)
            client.World.HighlightBlocks(client.World.Player, HighlightSlot, new List<BlockPos>());
        highlighted = false;
        lastTarget = null;
        nextVeinScan = 0;
    }

    public override void Dispose()
    {
        Clear();
        if (client != null)
        {
            client.Event.LevelFinalize -= RequestSettings;
            client.Event.LeaveWorld -= Clear;
            client.Event.UnregisterGameTickListener(listener);
        }
        base.Dispose();
    }
}
