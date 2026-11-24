using System.Linq;
using Vintagestory.API.MathTools;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace paxelvanilla.src.block;

public class BlockMoldFrame : Block
{
    public override void OnEntityCollide(IWorldAccessor world, Entity entity, BlockPos pos,
        BlockFacing facing, Vec3d collideSpeed, bool isImpact)
    {
        if (world.Side == EnumAppSide.Server
            && world.BlockAccessor.GetBlockEntity(pos) is BlockEntityMoldFrame frame
            && frame.ExposedTemperature > 300 && world.Rand.NextDouble() < 0.05)
        {
            entity.ReceiveDamage(new DamageSource {
                Source = EnumDamageSource.Block, SourceBlock = this,
                Type = EnumDamageType.Fire, SourcePos = pos.ToVec3d()
            }, 0.5f);
        }
        base.OnEntityCollide(world, entity, pos, facing, collideSpeed, isImpact);
    }

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer player)
    {
        var molds = world.Blocks.Where(b => b.Code?.Domain == "paxelvanilla" && b.Code.Path.StartsWith("toolmold-")
            && b.Variant["materialtype"] == "fired").Select(b => new ItemStack(b)).ToArray();
        var crucibles = world.Blocks.OfType<BlockSmeltedContainer>().Select(b => new ItemStack(b)).ToArray();
        return new[] {
            new WorldInteraction { ActionLangCode = "blockhelp-groundstorage-addone", MouseButton = EnumMouseButton.Right, Itemstacks = molds,
                GetMatchingStacks = (interaction, target, _) => world.BlockAccessor.GetBlockEntity(target.Position) is BlockEntityMoldFrame frame
                    && frame.Count < BlockEntityMoldFrame.MaxMolds ? interaction.Itemstacks : null },
            new WorldInteraction { ActionLangCode = "blockhelp-toolmold-pour", MouseButton = EnumMouseButton.Right,
                HotKeyCode = "shift", Itemstacks = crucibles,
                GetMatchingStacks = (interaction, target, _) => world.BlockAccessor.GetBlockEntity(target.Position) is BlockEntityMoldFrame frame
                    && frame.CanReceiveAny ? interaction.Itemstacks : null },
            new WorldInteraction { ActionLangCode = "blockhelp-toolmold-takeworkitem", MouseButton = EnumMouseButton.Right, RequireFreeHand = true,
                ShouldApply = (_, target, _) => SelectedMold(world, target) is { Shattered: false, IsFull: true, IsHardened: true } },
            new WorldInteraction { ActionLangCode = "blockhelp-toolmold-pickup", MouseButton = EnumMouseButton.Right, HotKeyCode = "ctrl", RequireFreeHand = true,
                ShouldApply = (_, target, _) => SelectedMold(world, target) is { FillLevel: 0, IsHot: false, Shattered: false } }
        };
    }

    private static FrameMold? SelectedMold(IWorldAccessor world, BlockSelection selection)
    {
        if (world.BlockAccessor.GetBlockEntity(selection.Position) is not BlockEntityMoldFrame frame) return null;
        int index = frame.SelectedMoldIndex(selection);
        return index >= 0 ? frame.Molds[index] : null;
    }

    // Let the native outline renderer highlight only the targeted selection box.
    public override bool DoPartialSelection(IWorldAccessor world, BlockPos pos) => true;

    public override bool DoPlaceBlock(IWorldAccessor world, IPlayer player, BlockSelection selection, ItemStack stack)
    {
        bool placed = base.DoPlaceBlock(world, player, selection, stack);
        if (placed && world.BlockAccessor.GetBlockEntity(selection.Position) is BlockEntityMoldFrame frame)
            frame.SetOrientation(player.Entity.Pos.Yaw);
        return placed;
    }

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer player, BlockSelection selection)
    {
        if (!world.Claims.TryAccess(player, selection.Position, EnumBlockAccessFlags.Use)) return false;
        return world.BlockAccessor.GetBlockEntity(selection.Position) is BlockEntityMoldFrame frame
            && frame.Interact(player, selection);
    }

    public override Cuboidf[] GetSelectionBoxes(IBlockAccessor accessor, BlockPos pos)
    {
        int count = (accessor.GetBlockEntity(pos) as BlockEntityMoldFrame)?.Count ?? 0;
        var boxes = new Cuboidf[count + 1];
        boxes[0] = new Cuboidf(0.03125f, 0, 0.03125f, 0.96875f, 1.3f / 16, 0.96875f);
        for (int i = 0; i < count; i++)
            boxes[i + 1] = new Cuboidf(1f / 16, (1.3f + 3 * i) / 16, 1f / 16,
                15f / 16, (4.3f + 3 * i) / 16, 15f / 16);
        return boxes;
    }

    public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer player, float multiplier = 1)
        => new[] { Pack(world, pos) };

    public override ItemStack OnPickBlock(IWorldAccessor world, BlockPos pos) => Pack(world, pos);

    private ItemStack Pack(IWorldAccessor world, BlockPos pos)
    {
        // Always drop an empty-frame variant; its contents travel in the item attributes.
        Block empty = world.GetBlock(CodeWithVariant("type", "mold0")) ?? this;
        var stack = new ItemStack(empty);
        if (world.BlockAccessor.GetBlockEntity(pos) is BlockEntityMoldFrame frame)
        {
            var contents = new TreeAttribute();
            frame.WriteContents(contents);
            if (frame.Count > 0) stack.Attributes["paxelMolds"] = contents;
        }
        return stack;
    }
}
