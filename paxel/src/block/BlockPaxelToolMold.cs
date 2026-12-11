using System;
using paxel.src.compat;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace paxel.src.block;

/// <summary>Adds a localized description for reusable Paxel tool molds.</summary>
public class BlockPaxelToolMold : BlockToolMold
{
    [ThreadStatic] private static BrokenCast? breaking;

    private sealed record BrokenCast(IWorldAccessor World, BlockPos Position, IPlayer Player)
    {
        internal ItemStack[]? Drops { get; set; }
    }

    /// <summary>Returns reuse instructions for reusable molds and the standard description for single-use molds.</summary>
    public override string GetItemDescText() => Attributes?["breaksWhenFilled"].AsBool() == false
        ? "<br><br>" + Lang.Get("paxel:paxelmold-reusable-description")
        : base.GetItemDescText();

    /// <summary>Awards smithing XP for a finished cast extracted by breaking the placed mold.</summary>
    public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
    {
        var levelUp = world.Side == EnumAppSide.Server ? world.Api.ModLoader.GetModSystem<LevelUpCastingCompatibility>() : null;
        if (levelUp?.CanAward(byPlayer) != true ||
            world.BlockAccessor.GetBlockEntity(pos) is not BlockEntityToolMold { Shattered: false, IsFull: true, IsHardened: true } mold)
        {
            base.OnBlockBroken(world, pos, byPlayer, dropQuantityMultiplier);
            return;
        }

        var previous = breaking;
        var extraction = new BrokenCast(world, pos.Copy(), byPlayer);
        breaking = extraction;
        try
        {
            base.OnBlockBroken(world, pos, byPlayer, dropQuantityMultiplier);
        }
        finally
        {
            breaking = previous;
        }

        if (extraction.Drops != null && !ReferenceEquals(world.BlockAccessor.GetBlockEntity(pos), mold))
            levelUp.AwardCasts(byPlayer, extraction.Drops, world.Logger);
    }

    /// <summary>Captures the actual drops during break extraction, excluding previews and chisel recovery.</summary>
    public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
    {
        var drops = base.GetDrops(world, pos, byPlayer, dropQuantityMultiplier);
        if (breaking is { } extraction && ReferenceEquals(world, extraction.World) &&
            ReferenceEquals(byPlayer, extraction.Player) && pos.Equals(extraction.Position))
            extraction.Drops = drops;
        return drops;
    }
}
