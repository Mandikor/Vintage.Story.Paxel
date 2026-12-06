using System;
using System.Linq;
using HarmonyLib;
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;
using paxel.src.item;

namespace paxel.src.system;

/// <summary>Mirrors the aimed block's crack progress onto the eligible mining targets.</summary>
public sealed class MiningCrackSystem : ModSystem
{
    private readonly Dictionary<BlockPos, BlockDamage> overlays = new();
    private ICoreClientAPI? client;
    private Action<BlockDamage>? drawCracks;
    private Action<BlockDamage>? removeCracks;
    private BlockSelection? selection;
    private ItemStack? stack;
    private int mode;
    private Vec3i rowDirection = new();
    private long nextScan;
    private long lastProgress;
    private long listener;

    /// <summary>Connects to the native decal renderer and listens for local breaking progress.</summary>
    public override void StartClientSide(ICoreClientAPI api)
    {
        if (api.World is not ClientMain game) return;
        // Use the renderer directly to avoid adding damage records or raising gameplay events.
        var draw = AccessTools.Method(typeof(SystemRenderDecals), "OnPlayerBreakingBlock", new[] { typeof(BlockDamage) });
        var remove = AccessTools.Method(typeof(SystemRenderDecals), "OnPlayerBrokenBlock", new[] { typeof(BlockDamage) });
        if (draw == null || remove == null) return;
        drawCracks = draw.CreateDelegate<Action<BlockDamage>>(game.decalSystem);
        removeCracks = remove.CreateDelegate<Action<BlockDamage>>(game.decalSystem);
        client = api;
        api.Event.OnPlayerBreakingBlock += UpdateCracks;
        api.Event.OnPlayerBrokenBlock += BlockBroken;
        api.Event.LeaveWorld += Clear;
        listener = api.Event.RegisterGameTickListener(CheckActiveMining, 40);
    }

    /// <summary>Updates the extra decals from the game's current block damage.</summary>
    private void UpdateCracks(BlockDamage damage)
    {
        if (client == null || client.World.Player is not { } player ||
            damage.ByPlayer?.PlayerUID != player.PlayerUID) return;
        var target = player.CurrentBlockSelection;
        var slot = player.InventoryManager.ActiveHotbarSlot;
        if (target?.Position == null || !target.Position.Equals(damage.Position) ||
            slot?.Itemstack?.Collectible is not ItemPaxel paxel || MiningPatterns.IsNaturalTrunk(damage.Block))
        {
            Clear();
            return;
        }

        int currentMode = paxel.EffectiveMiningMode(slot, player);
        var accessor = client.World.BlockAccessor;
        float resistance = damage.Block.GetResistance(accessor, damage.Position);
        if (currentMode == 0 || resistance <= 0 || damage.RemainingResistance >= resistance)
        {
            Clear();
            return;
        }

        long now = client.World.ElapsedMilliseconds;
        var row = currentMode is 1 or 2
            ? MiningPatterns.Offsets(currentMode, target.Face ?? BlockFacing.NORTH, player.Entity.Pos.Yaw)[1]
            : null;
        if (!ReferenceEquals(stack, slot.Itemstack) || mode != currentMode ||
            selection?.Position.Equals(target.Position) != true || selection.Face != target.Face ||
            (row != null && !rowDirection.Equals(row)))
        {
            Clear();
            stack = slot.Itemstack;
            selection = target.Clone();
            mode = currentMode;
            if (row != null) rowDirection = row;
        }

        if (now >= nextScan)
        {
            RefreshTargets(player, slot, target);
            nextScan = now + (currentMode == 5 ? 500 : 100);
        }

        lastProgress = now;
        float fractionRemaining = damage.RemainingResistance / resistance;
        foreach (var overlay in overlays.Values)
        {
            var block = accessor.GetBlock(overlay.Position);
            if (block.Id != overlay.Block.Id)
            {
                removeCracks!(overlay);
                overlay.DecalId = 0;
                continue;
            }
            overlay.RemainingResistance = fractionRemaining * block.GetResistance(accessor, overlay.Position);
            drawCracks!(overlay);
        }
    }

    /// <summary>Reconciles tracked decals with the current pattern, preserving progress between scans.</summary>
    private void RefreshTargets(IPlayer player, ItemSlot slot, BlockSelection target)
    {
        var world = client!.World;
        var positions = new HashSet<BlockPos>(MiningPatterns.Targets(world, player, slot, target, mode, ItemPaxel.Settings(client)));
        positions.Remove(target.Position); // The game renders the aimed block's decal.
        foreach (var overlay in overlays.Values.ToArray())
        {
            if (positions.Contains(overlay.Position) && world.BlockAccessor.GetBlock(overlay.Position).Id == overlay.Block.Id) continue;
            removeCracks!(overlay);
            overlays.Remove(overlay.Position);
        }
        foreach (var pos in positions)
        {
            if (!overlays.ContainsKey(pos))
                overlays.Add(pos, new BlockDamage { Position = pos, Block = world.BlockAccessor.GetBlock(pos) });
        }
    }

    /// <summary>Clears extra decals when the local player finishes breaking the aimed block.</summary>
    private void BlockBroken(BlockDamage damage)
    {
        if (damage.ByPlayer?.PlayerUID == client?.World.Player?.PlayerUID &&
            selection?.Position.Equals(damage.Position) == true) Clear();
    }

    /// <summary>Clears stale decals when mining stops, the target moves, or the tool or mode changes.</summary>
    private void CheckActiveMining(float dt)
    {
        if (selection == null || client == null) return;
        var player = client.World.Player;
        var target = player?.CurrentBlockSelection;
        var slot = player?.InventoryManager.ActiveHotbarSlot;
        if (client.IsGamePaused || player?.Entity.Controls?.LeftMouseDown != true ||
            target?.Position.Equals(selection.Position) != true || target.Face != selection.Face ||
            slot?.Itemstack?.Collectible is not ItemPaxel paxel || !ReferenceEquals(slot.Itemstack, stack) ||
            paxel.EffectiveMiningMode(slot, player) != mode || client.World.ElapsedMilliseconds - lastProgress > 200)
            Clear();
    }

    /// <summary>Removes the decals created by this system and forgets the active mining action.</summary>
    private void Clear()
    {
        foreach (var overlay in overlays.Values) removeCracks!(overlay);
        overlays.Clear();
        selection = null;
        stack = null;
        nextScan = 0;
    }

    /// <summary>Removes the extra decals and unregisters the client listeners.</summary>
    public override void Dispose()
    {
        Clear();
        if (client != null)
        {
            client.Event.OnPlayerBreakingBlock -= UpdateCracks;
            client.Event.OnPlayerBrokenBlock -= BlockBroken;
            client.Event.LeaveWorld -= Clear;
            client.Event.UnregisterGameTickListener(listener);
        }
        base.Dispose();
    }
}
