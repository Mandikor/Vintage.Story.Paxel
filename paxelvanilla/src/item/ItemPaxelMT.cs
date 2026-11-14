using System;
using System.Runtime.CompilerServices;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

#nullable disable

namespace paxelvanilla.src.item
{
    public class ItemPaxelMT : Item
    {
        const int LeafGroups = 7;

        static readonly SimpleParticleProperties dustParticles = new()
        {
            MinPos = new Vec3d(),
            AddPos = new Vec3d(),
            MinQuantity = 0,
            AddQuantity = 3,
            Color = ColorUtil.ToRgba(100, 200, 200, 200),
            GravityEffect = 1f,
            WithTerrainCollision = true,
            ParticleModel = EnumParticleModel.Quad,
            LifeLength = 0.5f,
            MinVelocity = new Vec3f(-1, 2, -1),
            AddVelocity = new Vec3f(2, 0, 2),
            MinSize = 0.07f,
            MaxSize = 0.1f,
            WindAffected = true
        };

        static ItemPaxelMT()
        {
            dustParticles.ParticleModel = EnumParticleModel.Quad;
            dustParticles.AddPos.Set(1, 1, 1);
            dustParticles.MinQuantity = 2;
            dustParticles.AddQuantity = 12;
            dustParticles.LifeLength = 4f;
            dustParticles.MinSize = 0.2f;
            dustParticles.MaxSize = 0.5f;
            dustParticles.MinVelocity.Set(-0.4f, -0.4f, -0.4f);
            dustParticles.AddVelocity.Set(0.8f, 1.2f, 0.8f);
            dustParticles.DieOnRainHeightmap = false;
            dustParticles.WindAffectednes = 0.5f;
        }

        public SkillItem[] toolModes;

        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);

            if (api.Side != EnumAppSide.Client) return;

            if (api is ICoreClientAPI capi)
            {
                toolModes = ObjectCacheUtil.GetOrCreate(api, "paxelMultiToolModes", () =>
                {
                    SkillItem[] modes =
                    [
                        new SkillItem() { Code = new AssetLocation("paxel-mp"), Name = Lang.Get("paxelvanilla:pickaxe") }.WithIcon(capi, capi.Gui.LoadSvgWithPadding(new AssetLocation("paxelvanilla:textures/icons/pickaxe.svg"), 64, 64, 2, ColorUtil.WhiteArgb)),
                        new SkillItem() { Code = new AssetLocation("paxel-ma"), Name = Lang.Get("paxelvanilla:axe") }.WithIcon(capi, capi.Gui.LoadSvgWithPadding(new AssetLocation("paxelvanilla:textures/icons/axe.svg"), 64, 64, 2, ColorUtil.WhiteArgb)),
                        new SkillItem() { Code = new AssetLocation("paxel-ms"), Name = Lang.Get("paxelvanilla:shovel") }.WithIcon(capi, capi.Gui.LoadSvgWithPadding(new AssetLocation("paxelvanilla:textures/icons/shovel.svg"), 64, 64, 2, ColorUtil.WhiteArgb)),
                    ];

                    if (capi != null)
                    {
                        SkillItem[] array = modes;
                        for (int i = 0; i < array.Length; i++)
                        {
                            array[i].TexturePremultipliedAlpha = false;
                        }
                    }

                    return modes;
                });
            }

        }

        public override void OnUnloaded(ICoreAPI api)
        {
            for (int i = 0; toolModes != null && i < toolModes.Length; i++)
            {
                toolModes[i]?.Dispose();
            }
        }

        public override SkillItem[] GetToolModes(ItemSlot slot, IClientPlayer forPlayer, BlockSelection blockSel)
        {
            //if (blockSel == null) return null;

            return toolModes;
        }

        public override int GetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSel)
        {
            string text = slot.Itemstack.Collectible.Code.ToString();
            int result;
            if (text.EndsWith("-mp"))
            {
                result = 0;
            }
            else if (text.EndsWith("-ma"))
            {
                result = 1;
            }
            else if (text.EndsWith("-ms"))
            {
                result = 2;
            }
            else
            {
                result = 0;
            }
            return result;
        }

        public override void SetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSel, int toolMode)
        {
            //if (blockSel == null) return;

            try
            {
                string text = slot.Itemstack.Collectible.Code.ToString();
                string text2 = "";
                string str = toolMode switch
                {
                    0 => "mp",
                    1 => "ma",
                    2 => "ms",
                    _ => "mp",
                };

                if (text.EndsWith("-mp"))
                {
                    string str2 = text[..^3];
                    text2 = str2 + "-" + str;
                }
                else if (text.EndsWith("-ma"))
                {
                    string str3 = text[..^3];
                    text2 = str3 + "-" + str;
                }
                else if (text.EndsWith("-ms"))
                {
                    string str4 = text[..^3];
                    text2 = str4 + "-" + str;
                }
                else
                {
                    string str5 = text[..^3];
                    text2 = str5 + "-" + str;
                }

                if (!string.IsNullOrEmpty(text2) && text != text2)
                {
                    CollectibleObject item = this.api.World.GetItem(new AssetLocation(text2));

                    if (item == null)
                    {
                        item = this.api.World.GetItem(new AssetLocation("paxelvanilla:" + text2));
                    }
                    if (item == null)
                    {
                        item = this.api.World.GetItem(new AssetLocation("game:" + text2));
                    }
                    if (item == null)
                    {
                        this.api.World.Logger.Error("ItemPaxel: Could not find item '" + text2 + "' when switching tool mode!");
                        this.api.World.Logger.Error("Current item code: " + text);
                        this.api.World.Logger.Error("Available items with 'paxel' in name:");
                        IList<Item> items = this.api.World.Items;
                        foreach (Item item2 in items)
                        {
                            string text3 = item2.Code.ToString();
                            bool flag7 = text3.Contains("paxel");
                            if (flag7)
                            {
                                this.api.World.Logger.Error("  - " + text3);
                            }
                        }
                    }
                    else
                    {
                        ItemStack itemStack = new ItemStack(item, 1);

                        itemStack.StackSize = slot.Itemstack.StackSize;

                        if (slot.Itemstack.Attributes != null)
                        {
                            itemStack.Attributes = slot.Itemstack.Attributes.Clone();
                        }

                        if (itemStack.Attributes == null)
                        {
                            itemStack.Attributes = new TreeAttribute();
                        }

                        itemStack.Attributes.SetInt("toolMode", toolMode);

                        slot.Itemstack = itemStack;

                        slot.MarkDirty();

                        if ((byPlayer?.Entity) != null)
                        {
                            this.api.World.PlaySoundAt(new AssetLocation("game:sounds/player/build"), byPlayer.Entity, byPlayer, true, 16f, 1f);
                        }

                        ILogger logger = this.api.World.Logger;

                        DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(31, 2);

                        defaultInterpolatedStringHandler.AppendLiteral("ItemPaxel: Switched from ");

                        defaultInterpolatedStringHandler.AppendFormatted(text);

                        defaultInterpolatedStringHandler.AppendLiteral(" to ");

                        defaultInterpolatedStringHandler.AppendFormatted<AssetLocation>(item.Code);

                        logger.Event(defaultInterpolatedStringHandler.ToStringAndClear());
                    }
                }
                else
                {
                    if (slot.Itemstack.Attributes == null)
                    {
                        slot.Itemstack.Attributes = new TreeAttribute();
                    }

                    slot.Itemstack.Attributes.SetInt("toolMode", toolMode);
                }
            }
            catch (Exception value)
            {
                ILogger logger2 = this.api.World.Logger;

                DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(31, 1);

                defaultInterpolatedStringHandler.AppendLiteral("ItemPaxel.SetToolMode error: ");

                defaultInterpolatedStringHandler.AppendFormatted<Exception>(value);

                logger2.Error(defaultInterpolatedStringHandler.ToStringAndClear());
            }
        }

        public override WorldInteraction[] GetHeldInteractionHelp(ItemSlot itemSlot) => new WorldInteraction[] {
                new()
                {
                    ActionLangCode = "paxelvanilla:heldhelp-settoolmode",
                    HotKeyCode = "toolmodeselect",
                    MouseButton = EnumMouseButton.None
                }
            }.Append(base.GetHeldInteractionHelp(itemSlot));

        public override string GetHeldTpUseAnimation(ItemSlot activeHotbarSlot, Entity forEntity)
        {
            //if (api is ICoreClientAPI { World.Player.WorldData.CurrentGameMode: EnumGameMode.Creative }) return null;

            return base.GetHeldTpUseAnimation(activeHotbarSlot, forEntity);
        }

        public override string GetHeldTpHitAnimation(ItemSlot slot, Entity byEntity)
        {
            //if (api is ICoreClientAPI { World.Player.WorldData.CurrentGameMode: EnumGameMode.Creative }) return null;

            int toolMode = this.GetToolMode(slot, (byEntity is EntityPlayer entityPlayer) ? entityPlayer.Player : null, null);

            if (((byEntity is EntityPlayer entityPlayer2) ? entityPlayer2.EntitySelection : null) != null)
            {
                string result = toolMode switch
                {
                    0 => "pickaxe",
                    1 => "axehit",
                    2 => "shoveldig",
                    _ => "pickaxe",
                };

                return result;
            }

            return base.GetHeldTpHitAnimation(slot, byEntity);
        }

        public override float OnBlockBreaking(IPlayer player, BlockSelection blockSel, ItemSlot itemSlot, float remainingResistance, float dt, int counter)
        {
            int toolMode = this.GetToolMode(itemSlot, player, blockSel);

            if (toolMode == 1)
            {
                ITreeAttribute tempAttr = itemSlot.Itemstack.TempAttributes;
                int posx = tempAttr.GetInt("lastposX", -1);
                int posy = tempAttr.GetInt("lastposY", -1);
                int posz = tempAttr.GetInt("lastposZ", -1);
                float treeResistance;

                BlockPos pos = blockSel.Position;

                if (pos.X != posx || pos.Y != posy || pos.Z != posz || counter % 30 == 0)
                {
                    FindTree(player.Entity.World, pos, out int baseResistance, out int woodTier);
                    if (itemSlot.Itemstack.Collectible.GetToolTier(itemSlot) < woodTier - 3) return remainingResistance;   // stone axe cannot cut tropical woods except Kapok (which is soft); copper/scrap axe cannot cut ebony
                    treeResistance = (float)Math.Max(1, Math.Sqrt(baseResistance / 1.45));

                    tempAttr.SetFloat("treeResistance", treeResistance);
                }
                else treeResistance = tempAttr.GetFloat("treeResistance", 1);

                tempAttr.SetInt("lastposX", pos.X);
                tempAttr.SetInt("lastposY", pos.Y);
                tempAttr.SetInt("lastposZ", pos.Z);

                return base.OnBlockBreaking(player, blockSel, itemSlot, remainingResistance, dt / treeResistance, counter);
            }
            else
            {
                return base.OnBlockBreaking(player, blockSel, itemSlot, remainingResistance, dt, counter);
            }
        }

        public override bool OnBlockBrokenWith(IWorldAccessor world, Entity byEntity, ItemSlot itemslot, BlockSelection blockSel, float dropQuantityMultiplier = 1)
        {
            EntityPlayer entityPlayer = byEntity as EntityPlayer;
            int toolMode = this.GetToolMode(itemslot, entityPlayer?.Player, blockSel);

            if (toolMode == 1)
            {
                IPlayer byPlayer = null;
                if (byEntity is EntityPlayer player) byPlayer = byEntity.World.PlayerByUid(player.PlayerUID);

                double windspeed = api.ModLoader.GetModSystem<WeatherSystemBase>()?.WeatherDataSlowAccess.GetWindSpeed(byEntity.Pos.XYZ) ?? 0;

                Stack<BlockPos> foundPositions = FindTree(world, blockSel.Position, out int _, out int woodTier);

                if (foundPositions.Count == 0)
                {
                    return base.OnBlockBrokenWith(world, byEntity, itemslot, blockSel, dropQuantityMultiplier);
                }

                EnumItemDamageSource[] damagedBy = GetDamagedBy(itemslot);
                bool damageable = damagedBy != null && damagedBy.Contains(EnumItemDamageSource.BlockBreaking);

                float leavesMul = 1;
                float leavesBranchyMul = 0.8f;
                int blocksbroken = 0;

                bool axeHasDurability = true;
                while (foundPositions.Count > 0)
                {
                    BlockPos pos = foundPositions.Pop();

                    Block block = world.BlockAccessor.GetBlock(pos);

                    bool isLog = block.BlockMaterial == EnumBlockMaterial.Wood;
                    if (isLog && !axeHasDurability) continue;

                    blocksbroken++;
                    bool isBranchy = block.Code.Path.Contains("branchy");
                    bool isLeaves = block.BlockMaterial == EnumBlockMaterial.Leaves;

                    world.BlockAccessor.BreakBlock(pos, byPlayer, isLeaves ? leavesMul : (isBranchy ? leavesBranchyMul : 1));

                    if (world.Side == EnumAppSide.Client)
                    {
                        dustParticles.Color = block.GetRandomColor(world.Api as ICoreClientAPI, pos, BlockFacing.UP);
                        dustParticles.Color |= 255 << 24;
                        dustParticles.MinPos.Set(pos.X, pos.Y, pos.Z);

                        if (block.BlockMaterial == EnumBlockMaterial.Leaves)
                        {
                            dustParticles.GravityEffect = (float)world.Rand.NextDouble() * 0.1f + 0.01f;
                            dustParticles.ParticleModel = EnumParticleModel.Quad;
                            dustParticles.MinVelocity.Set(-0.4f + 4 * (float)windspeed, -0.4f, -0.4f);
                            dustParticles.AddVelocity.Set(0.8f + 4 * (float)windspeed, 1.2f, 0.8f);
                        }
                        else
                        {
                            dustParticles.GravityEffect = 0.8f;
                            dustParticles.ParticleModel = EnumParticleModel.Cube;
                            dustParticles.MinVelocity.Set(-0.4f + (float)windspeed, -0.4f, -0.4f);
                            dustParticles.AddVelocity.Set(0.8f + (float)windspeed, 1.2f, 0.8f);
                        }

                        world.SpawnParticles(dustParticles);
                    }

                    if (damageable && isLog)
                    {
                        DamageItem(world, byEntity, itemslot);
                        if (itemslot.Itemstack == null) axeHasDurability = false;
                    }

                    if (isLeaves && leavesMul > 0.03f) leavesMul *= 0.85f;
                    if (isBranchy && leavesBranchyMul > 0.015f) leavesBranchyMul *= 0.7f;
                }

                if (blocksbroken > 35 && axeHasDurability)
                {
                    api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/treefell"), blockSel.Position, -0.25, byPlayer, false, 32, GameMath.Clamp(blocksbroken / 100f, 0.25f, 1));
                }

                return true;
            }
            else
            {
                return base.OnBlockBrokenWith(world, byEntity, itemslot, blockSel, dropQuantityMultiplier);
            }
        }


        /// <summary>
        /// Resistance is based on 1 for leaves, 2 for branchy leaves, and 4-8 for logs depending on woodTier.
        /// WoodTier is 3 for softwoods (Janka hardness up to about 1000), 4 for temperate hardwoods (Janka hardness 1000-2000), 5 for tropical hardwoods (Janka hardness 2000-3000), and 6 for ebony (Janka hardness over 3000)
        /// </summary>
        /// <param name="world"></param>
        /// <param name="startPos"></param>
        /// <param name="resistance"></param>
        /// <param name="woodTier"></param>
        /// <returns></returns>
        public static Stack<BlockPos> FindTree(IWorldAccessor world, BlockPos startPos, out int resistance, out int woodTier)
        {
            Queue<Vec4i> queue = new();
            Queue<Vec4i> leafqueue = new();
            HashSet<BlockPos> checkedPositions = [];
            Stack<BlockPos> foundPositions = new();
            resistance = 0;
            woodTier = 0;

            Block block = world.BlockAccessor.GetBlock(startPos);
            if (block.Code == null) return foundPositions;

            string treeFellingGroupCode = block.Attributes?["treeFellingGroupCode"].AsString();
            int spreadIndex = block.Attributes?["treeFellingGroupSpreadIndex"].AsInt(0) ?? 0;
            if (block.Attributes?["treeFellingCanChop"].AsBool(true) == false) return foundPositions;

            EnumTreeFellingBehavior bh = EnumTreeFellingBehavior.Chop;

            if (block is ICustomTreeFellingBehavior ctfbh)
            {
                bh = ctfbh.GetTreeFellingBehavior(startPos, null, spreadIndex);
                if (bh == EnumTreeFellingBehavior.NoChop)
                {
                    resistance = foundPositions.Count;
                    return foundPositions;
                }
            }

            // Must start with a log
            if (spreadIndex < 2) return foundPositions;
            if (treeFellingGroupCode == null) return foundPositions;

            queue.Enqueue(new Vec4i(startPos, spreadIndex));
            checkedPositions.Add(startPos);
            int[] adjacentLeafGroupsCounts = new int[LeafGroups];

            while (queue.Count > 0)
            {
                Vec4i pos = queue.Dequeue();
                foundPositions.Push(new BlockPos(pos.X, pos.Y, pos.Z));   // dimension-correct because pos.Y contains the dimension
                resistance += pos.W + 1;      // leaves -> 1; branchyleaves -> 2; softwood -> 4 etc.
                if (woodTier == 0) woodTier = pos.W;
                if (foundPositions.Count > 2500) break;

                block = world.BlockAccessor.GetBlockRaw(pos.X, pos.Y, pos.Z, BlockLayersAccess.Solid);
                if (block is ICustomTreeFellingBehavior ctfbhh)
                {
                    bh = ctfbhh.GetTreeFellingBehavior(startPos, null, spreadIndex);
                }
                if (bh == EnumTreeFellingBehavior.NoChop) continue;

                OnTreeBlock(pos, world.BlockAccessor, checkedPositions, startPos, bh == EnumTreeFellingBehavior.ChopSpreadVertical, treeFellingGroupCode, queue, leafqueue, adjacentLeafGroupsCounts);
            }

            // Find which is the most prevalent of the 7 possible adjacentLeafGroups
            int maxCount = 0;
            int maxI = -1;
            for (int i = 0; i < adjacentLeafGroupsCounts.Length; i++)
            {
                if (adjacentLeafGroupsCounts[i] > maxCount)
                {
                    maxCount = adjacentLeafGroupsCounts[i];
                    maxI = i;
                }
            }
            // If we found adjacentleaves using the leafgroup system, update the treeFellingGroupCode for the leaves search, using the most commonly found group
            // The purpose of this is to avoid chopping the "wrong" leaf in those cases where trees are growing close together and one of tree 2's leaves is the first leaf found when chopping tree 1
            if (maxI >= 0) treeFellingGroupCode = (maxI + 1) + treeFellingGroupCode;

            while (leafqueue.Count > 0)
            {
                Vec4i pos = leafqueue.Dequeue();
                foundPositions.Push(new BlockPos(pos.X, pos.Y, pos.Z));   // dimension-correct because pos.Y contains the dimension
                resistance += pos.W + 1;      // leaves -> 1; branchyleaves -> 2; softwood -> 4 etc.
                if (foundPositions.Count > 2500) break;

                OnTreeBlock(pos, world.BlockAccessor, checkedPositions, startPos, bh == EnumTreeFellingBehavior.ChopSpreadVertical, treeFellingGroupCode, leafqueue, null, null);
            }

            return foundPositions;
        }

        private static void OnTreeBlock(Vec4i pos, IBlockAccessor blockAccessor, HashSet<BlockPos> checkedPositions, BlockPos startPos, bool chopSpreadVertical, string treeFellingGroupCode, Queue<Vec4i> queue, Queue<Vec4i> leafqueue, int[] adjacentLeaves)
        {
            Queue<Vec4i> outqueue;
            for (int i = 0; i < Vec3i.DirectAndIndirectNeighbours.Length; i++)
            {
                Vec3i facing = Vec3i.DirectAndIndirectNeighbours[i];
                BlockPos neibPos = new(pos.X + facing.X, pos.Y + facing.Y, pos.Z + facing.Z);

                float hordist = GameMath.Sqrt(neibPos.HorDistanceSqTo(startPos.X, startPos.Z));
                float vertdist = (neibPos.Y - startPos.Y);

                // "only breaks blocks inside an upside down square base pyramid"
                float f = chopSpreadVertical ? 0.5f : 2;
                if (hordist - 1 >= f * vertdist) continue;
                if (checkedPositions.Contains(neibPos)) continue;

                Block block = blockAccessor.GetBlock(neibPos, BlockLayersAccess.Solid);
                if (block.Code == null || block.Id == 0) continue;   // Skip air blocks

                string ngcode = block.Attributes?["treeFellingGroupCode"].AsString();

                // Only break the same type tree blocks
                if (ngcode != treeFellingGroupCode)
                {
                    if (ngcode == null || leafqueue == null) continue;
                    // Leaves now can carry treeSubType value of 1-7 therefore do a separate check for the leaves
                    if (block.BlockMaterial == EnumBlockMaterial.Leaves && ngcode.Length == treeFellingGroupCode.Length + 1 && ngcode.EndsWithOrdinal(treeFellingGroupCode))
                    {
                        outqueue = leafqueue;
                        int leafGroup = GameMath.Clamp(ngcode[0] - '0', 1, 7);
                        adjacentLeaves[leafGroup - 1]++;
                    }
                    else continue;
                }
                else outqueue = queue;

                // Only spread from "high to low". i.e. spread from log to leaves, but not from leaves to logs
                int nspreadIndex = block.Attributes?["treeFellingGroupSpreadIndex"].AsInt(0) ?? 0;
                if (pos.W < nspreadIndex) continue;

                checkedPositions.Add(neibPos);

                if (chopSpreadVertical && !facing.Equals(0, 1, 0) && nspreadIndex > 0) continue;

                outqueue.Enqueue(new Vec4i(neibPos, nspreadIndex));
            }
        }
    }

    public enum EnumTreeFellingBehavior
    {
        NoChop,
        Chop,
        ChopSpreadVertical
    }

    public interface ICustomTreeFellingBehavior
    {
        EnumTreeFellingBehavior GetTreeFellingBehavior(BlockPos pos, Vec3i fromDir, int spreadIndex);
    }
}
