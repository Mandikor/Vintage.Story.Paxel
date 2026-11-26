using System;
using System.Linq;
using ProtoBuf;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using paxelvanilla.src.item;

namespace paxelvanilla.src.system;

[ProtoContract]
public sealed class SingleBlockOverridePacket
{
    [ProtoMember(1)] public bool Held;
}

public sealed class SingleBlockOverrideSystem : ModSystem
{
    public const string Hotkey = "paxelvanilla-singleblock";
    private const string Channel = "paxelvanilla:singleblock";
    private readonly Dictionary<string, long> heldUntil = new();
    private ICoreClientAPI? client;
    private ICoreServerAPI? server;
    private IClientNetworkChannel? channel;
    private long listener;
    private long nextHeartbeat;
    private bool sentHeld;

    public override void StartClientSide(ICoreClientAPI api)
    {
        client = api;
        channel = api.Network.RegisterChannel(Channel).RegisterMessageType<SingleBlockOverridePacket>();
        api.Input.RegisterHotKey(Hotkey, Lang.Get("paxelvanilla:singleblock-hotkey"), GlKeys.V, HotkeyType.CharacterControls);
        // Poll the current mapping, including releases and changes in the controls menu.
        api.Input.SetHotKeyHandler(Hotkey, _ => false);
        api.Event.LeaveWorld += Reset;
        listener = api.Event.RegisterGameTickListener(_ => ClientHeld(), 20);
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        server = api;
        api.Network.RegisterChannel(Channel).RegisterMessageType<SingleBlockOverridePacket>()
            .SetMessageHandler<SingleBlockOverridePacket>((player, packet) =>
            {
                if (packet.Held && player.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible is ItemPaxelMT
                    && ItemPaxelMT.Settings(api).Enabled)
                    heldUntil[player.PlayerUID] = api.World.ElapsedMilliseconds + 1500;
                else heldUntil.Remove(player.PlayerUID);
            });
        api.Event.PlayerDisconnect += Disconnected;
    }

    private void Disconnected(IServerPlayer player) => heldUntil.Remove(player.PlayerUID);

    public bool Held(IPlayer? player)
    {
        if (client != null) return player == client.World.Player && ClientHeld();
        return server != null && ServerHeld(player, server.World.ElapsedMilliseconds);
    }

    private bool ServerHeld(IPlayer? player, long now) =>
        player != null && heldUntil.TryGetValue(player.PlayerUID, out long until) && until > now;

    private bool ClientHeld()
    {
        if (client == null) return false;
        var player = client.World.Player;
        bool held = player?.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible is ItemPaxelMT
            && ItemPaxelMT.Settings(client).Enabled && !client.IsGamePaused
            && !client.Gui.OpenedGuis.Any(dialog => dialog.CaptureAllInputs())
            && MappingHeld(client.Input);
        long now = client.World.ElapsedMilliseconds;
        if (channel?.Connected == true && (held != sentHeld || held && now >= nextHeartbeat))
        {
            channel.SendPacket(new SingleBlockOverridePacket { Held = held });
            sentHeld = held;
            nextHeartbeat = now + 250;
        }
        return held;
    }

    private static bool MappingHeld(IInputAPI input)
    {
        var key = input.GetHotKeyByCode(Hotkey)?.CurrentMapping;
        if (key == null || key.KeyCode <= 0) return false;
        bool[] state = input.KeyboardKeyState;
        bool Down(int code) => code >= 0 && code < state.Length && state[code];
        // Require exact modifiers, while allowing a modifier itself as the assigned key.
        bool Modifier(GlKeys left, GlKeys right) => Down((int)left) || Down((int)right);
        return Down(key.KeyCode) && (!key.SecondKeyCode.HasValue || Down(key.SecondKeyCode.Value))
            && (key.Ctrl || key.KeyCode is (int)GlKeys.LControl or (int)GlKeys.RControl) == Modifier(GlKeys.LControl, GlKeys.RControl)
            && (key.Shift || key.KeyCode is (int)GlKeys.LShift or (int)GlKeys.RShift) == Modifier(GlKeys.LShift, GlKeys.RShift)
            && (key.Alt || key.KeyCode is (int)GlKeys.LAlt or (int)GlKeys.RAlt) == Modifier(GlKeys.LAlt, GlKeys.RAlt);
    }

    private void Reset()
    {
        if (sentHeld && channel?.Connected == true) channel.SendPacket(new SingleBlockOverridePacket());
        sentHeld = false;
        nextHeartbeat = 0;
    }

    public override void Dispose()
    {
        Reset();
        if (client != null)
        {
            client.Event.LeaveWorld -= Reset;
            client.Event.UnregisterGameTickListener(listener);
        }
        if (server != null) server.Event.PlayerDisconnect -= Disconnected;
        heldUntil.Clear();
        base.Dispose();
    }
}
