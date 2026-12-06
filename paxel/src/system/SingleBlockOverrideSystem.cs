using System;
using System.Linq;
using ProtoBuf;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using paxel.src.item;

namespace paxel.src.system;

/// <summary>Carries the client's current held-key state to the server.</summary>
[ProtoContract]
public sealed class SingleBlockOverridePacket
{
    [ProtoMember(1)] public bool Held;
}

/// <summary>Temporarily selects single-block mining while the configured key is held.</summary>
public sealed class SingleBlockOverrideSystem : ModSystem
{
    public const string Hotkey = "paxel-singleblock";
    private const string Channel = "paxel:singleblock";
    private readonly Dictionary<string, long> heldUntil = new();
    private ICoreClientAPI? client;
    private ICoreServerAPI? server;
    private IClientNetworkChannel? channel;
    private long listener;
    private long nextHeartbeat;
    private bool sentHeld;

    /// <summary>Registers the hotkey and polls its current binding and held state.</summary>
    public override void StartClientSide(ICoreClientAPI api)
    {
        client = api;
        channel = api.Network.RegisterChannel(Channel).RegisterMessageType<SingleBlockOverridePacket>();
        api.Input.RegisterHotKey(Hotkey, Lang.Get("paxel:singleblock-hotkey"), GlKeys.V, HotkeyType.CharacterControls);
        // Poll the current mapping, including releases and changes in the controls menu.
        api.Input.SetHotKeyHandler(Hotkey, _ => false);
        api.Event.LeaveWorld += Reset;
        listener = api.Event.RegisterGameTickListener(_ => ClientHeld(), 20);
    }

    /// <summary>Validates incoming held states and gives each accepted state an expiration time.</summary>
    public override void StartServerSide(ICoreServerAPI api)
    {
        server = api;
        api.Network.RegisterChannel(Channel).RegisterMessageType<SingleBlockOverridePacket>()
            .SetMessageHandler<SingleBlockOverridePacket>((player, packet) =>
            {
                if (packet.Held && player.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible is ItemPaxel
                    && ItemPaxel.Settings(api).Enabled)
                    heldUntil[player.PlayerUID] = api.World.ElapsedMilliseconds + 1500;
                else heldUntil.Remove(player.PlayerUID);
            });
        api.Event.PlayerDisconnect += Disconnected;
    }

    /// <summary>Discards the held state for a player who leaves the server.</summary>
    private void Disconnected(IServerPlayer player) => heldUntil.Remove(player.PlayerUID);

    /// <summary>Reports whether the override applies to the specified player on the current side.</summary>
    public bool Held(IPlayer? player)
    {
        if (client != null) return player == client.World.Player && ClientHeld();
        return server != null && ServerHeld(player, server.World.ElapsedMilliseconds);
    }

    /// <summary>Checks whether the player's most recent held state is still valid.</summary>
    private bool ServerHeld(IPlayer? player, long now) =>
        player != null && heldUntil.TryGetValue(player.PlayerUID, out long until) && until > now;

    /// <summary>Checks whether the local player can use the override and sends changes and heartbeats to the server.</summary>
    private bool ClientHeld()
    {
        if (client == null) return false;
        var player = client.World.Player;
        bool held = player?.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible is ItemPaxel
            && ItemPaxel.Settings(client).Enabled && !client.IsGamePaused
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

    /// <summary>Checks the configured key, optional second key, and exact modifier state.</summary>
    private static bool MappingHeld(IInputAPI input)
    {
        var key = input.GetHotKeyByCode(Hotkey)?.CurrentMapping;
        if (key == null || key.KeyCode <= 0) return false;
        bool[] state = input.KeyboardKeyState;
        /// <summary>Checks a key code against the keyboard state array with bounds checking.</summary>
        bool Down(int code) => code >= 0 && code < state.Length && state[code];
        // Require exact modifiers, while allowing a modifier itself as the assigned key.
        /// <summary>Checks whether either side of a modifier key is pressed.</summary>
        bool Modifier(GlKeys left, GlKeys right) => Down((int)left) || Down((int)right);
        return Down(key.KeyCode) && (!key.SecondKeyCode.HasValue || Down(key.SecondKeyCode.Value))
            && (key.Ctrl || key.KeyCode is (int)GlKeys.LControl or (int)GlKeys.RControl) == Modifier(GlKeys.LControl, GlKeys.RControl)
            && (key.Shift || key.KeyCode is (int)GlKeys.LShift or (int)GlKeys.RShift) == Modifier(GlKeys.LShift, GlKeys.RShift)
            && (key.Alt || key.KeyCode is (int)GlKeys.LAlt or (int)GlKeys.RAlt) == Modifier(GlKeys.LAlt, GlKeys.RAlt);
    }

    /// <summary>Clears the local held state and sends a release if the server still expects a held key.</summary>
    private void Reset()
    {
        if (sentHeld && channel?.Connected == true) channel.SendPacket(new SingleBlockOverridePacket());
        sentHeld = false;
        nextHeartbeat = 0;
    }

    /// <summary>Releases the override, unregisters listeners, and clears stored player states.</summary>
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
