using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Util;

#nullable disable

namespace paxelvanilla.src.block
{
    class BlockMoldFrame : Block
    {
        public int MoldCount
        {
            get
            {
                switch (LastCodePart())
                {
                    case "mold0":
                        return 0;
                    case "mold1":
                        return 1;
                    case "mold2":
                        return 2;
                    case "mold3":
                        return 3;
                    case "mold4":
                        return 4;
                }
                return -1;
            }
        }

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            int moldcount = MoldCount;
            ItemStack itemstack = byPlayer.InventoryManager.ActiveHotbarSlot?.Itemstack;

            if (itemstack != null && itemstack.Collectible.Code.Path == "mold" && MoldCount != 4)
            {
                if (byPlayer != null && byPlayer.WorldData.CurrentGameMode == EnumGameMode.Survival)
                {
                    byPlayer.InventoryManager.ActiveHotbarSlot.TakeOut(1);
                }

                Block block = world.GetBlock(CodeWithParts(GetNextMoldCount()));
                world.BlockAccessor.ExchangeBlock(block.BlockId, blockSel.Position);
                world.BlockAccessor.MarkBlockDirty(blockSel.Position);

                return true;
            }
            return false;
        }

        string GetNextMoldCount()
        {
            if (MoldCount != 4)
                return $"mold{MoldCount + 1}";
            else 
                return "";
        }


        public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
        {
            if (MoldCount == 4) return null;

            return new WorldInteraction[]
            {
                new WorldInteraction()
                {
                    ActionLangCode = "blockhelp-moldframe-addmold",
                    MouseButton = EnumMouseButton.Right,
                    Itemstacks = new ItemStack[] { new ItemStack(world.GetItem(new AssetLocation("mold"))) }
                }
            }.Append(base.GetPlacedBlockInteractionHelp(world, selection, forPlayer));
        }
    }
}
