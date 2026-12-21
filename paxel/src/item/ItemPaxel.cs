using System;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;
using paxel.src.compat;

#nullable disable

namespace paxel.src.item
{
    /// <summary>Implements the Paxel multitool, including material-based tool selection and tree felling.</summary>
    public partial class ItemPaxel : Item
    {
        const int LeafGroups = 7;

        const string PickaxeHitAnimation = "pickaxe";
        const string AxeHitAnimation = "axechop";
        const string ShovelHitAnimation = "shoveldig";
        const string ShovelUseAnimation = "interactstaticlong";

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

        ModelTransform axeTpHandTransform;
        ModelTransform shovelTpHandTransform;

        /// <summary>Initializes the shared dust particle settings used during tree felling.</summary>
        static ItemPaxel()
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

        /// <summary>Loads the model transforms for the axe and shovel holding poses.</summary>
        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);

            axeTpHandTransform = Attributes?["paxelAxeTpHandTransform"]?.AsObject<ModelTransform>()?.EnsureDefaultValues();
            shovelTpHandTransform = Attributes?["paxelShovelTpHandTransform"]?.AsObject<ModelTransform>()?.EnsureDefaultValues();
        }

        /// <summary>Reads the material of the selected block, falling back to air for a missing selection.</summary>
        private static EnumBlockMaterial GetBlockMaterial(IWorldAccessor world, BlockSelection blockSel)
        {
            if (world?.BlockAccessor == null || blockSel?.Position == null) return EnumBlockMaterial.Air;
            Block block = world.BlockAccessor.GetBlock(blockSel.Position);
            return block?.BlockMaterial ?? EnumBlockMaterial.Air;
        }

        /// <summary>Gets the current block selection from the player who owns the inventory slot.</summary>
        private static BlockSelection GetBlockSelection(ItemSlot slot)
        {
            if (slot?.Inventory is InventoryBasePlayer playerInventory)
            {
                return playerInventory.Player?.CurrentBlockSelection;
            }
            return null;
        }

        /// <summary>Gets the current block selection from a player entity.</summary>
        private static BlockSelection GetBlockSelection(Entity entity)
        {
            return (entity as EntityPlayer)?.BlockSelection;
        }

        /// <summary>Selects the axe, shovel, or pickaxe behavior for a block material.</summary>
        internal static EnumTool ToolForMaterial(EnumBlockMaterial material)
        {
            return material switch
            {
                EnumBlockMaterial.Wood or EnumBlockMaterial.Plant or EnumBlockMaterial.Leaves => EnumTool.Axe,
                EnumBlockMaterial.Soil or EnumBlockMaterial.Sand or EnumBlockMaterial.Gravel or EnumBlockMaterial.Snow => EnumTool.Shovel,
                _ => EnumTool.Pickaxe
            };
        }

        /// <summary>Checks whether a material belongs to the wood or leaves felling path.</summary>
        private static bool IsTreeMaterial(EnumBlockMaterial material)
        {
            return material == EnumBlockMaterial.Wood || material == EnumBlockMaterial.Leaves;
        }

        /// <summary>
        /// Checks whether the entity is holding the attack button.
        /// Used so the paxel only changes its pose while it is being used, not merely while a block is looked at.
        /// </summary>
        private static bool IsMining(Entity entity)
        {
            return entity is EntityAgent agent && agent.Controls?.LeftMouseDown == true;
        }

        /// <summary>
        /// True while the player is holding the use button (right mouse).
        /// </summary>
        private static bool IsUsingItem(Entity entity)
        {
            return entity is EntityAgent agent && agent.Controls?.RightMouseDown == true;
        }

        /// <summary>Resolves the tool behavior for a valid selected block.</summary>
        private EnumTool? GetToolForBlockSelection(BlockSelection blockSel)
        {
            if (blockSel?.Position == null || api?.World?.BlockAccessor == null) return null;

            Block block = api.World.BlockAccessor.GetBlock(blockSel.Position);
            if (block == null || block.Id == 0) return null;

            return ToolForMaterial(block.BlockMaterial);
        }

        /// <summary>
        /// Tool matching the block the player is currently mining, or null when the paxel is not in use.
        /// </summary>
        private EnumTool? GetMiningTool(ItemSlot slot)
        {
            if (slot?.Inventory is not InventoryBasePlayer playerInventory) return null;

            EntityPlayer player = playerInventory.Player?.Entity;
            if (player == null || !IsMining(player)) return null;

            return GetToolForBlockSelection(player.BlockSelection);
        }

        /// <summary>Reports the tool for the selected block or the item's default tool.</summary>
        public override EnumTool? GetTool(ItemSlot slot)
        {
            EnumTool? tool = GetToolForBlockSelection(GetBlockSelection(slot));
            return tool ?? base.GetTool(slot);
        }

        /// <summary>Chooses the third-person hit animation for the selected block material.</summary>
        public override string GetHeldTpHitAnimation(ItemSlot slot, Entity byEntity)
        {
            // The engine queries this before starting the hand action as well as while
            // it is running. Selecting an animation must not depend on mouse timing;
            // the engine decides whether to play it. Only the render pose is gated.
            return GetToolForBlockSelection(GetBlockSelection(byEntity) ?? GetBlockSelection(slot)) switch
            {
                EnumTool.Axe => AxeHitAnimation,
                EnumTool.Shovel => ShovelHitAnimation,
                _ => base.GetHeldTpHitAnimation(slot, byEntity)
            };
        }

        /// <summary>Starts the matching mining animation and stops any incompatible mining animation.</summary>
        private static void EnsureMiningAnimation(EntityPlayer player, EnumTool tool)
        {
            if (player?.AnimManager is not PlayerAnimationManager animations) return;

            string animation = tool switch
            {
                EnumTool.Axe => AxeHitAnimation,
                EnumTool.Shovel => ShovelHitAnimation,
                _ => PickaxeHitAnimation
            };

            // A material change may leave the previous (authoritative pickaxe)
            // animation active. Stop it explicitly before changing the held action.
            if (animations.lastRunningHeldHitAnimation != animation)
            {
                animations.StopAnimation(animations.lastRunningHeldHitAnimation);
            }
            else if (animations.IsAnimationActive(animation))
            {
                return;
            }

            // PlayerAnimationManager selects and synchronizes the FP/TP variants.
            // Never reset an active animation here: that would freeze it at frame 0.
            if (!animations.IsAnimationActive(animation)) animations.ResetAnimation(animation);
            animations.StartHeldHitAnim(animation);
        }

        /// <summary>Keeps custom use animations and otherwise chooses an animation based on the selected block.</summary>
        public override string GetHeldTpUseAnimation(ItemSlot activeHotbarSlot, Entity forEntity)
        {
            // Behaviors such as Sharpenable provide their own use animation (e.g. bladegrinding), keep those.
            string baseAnimation = base.GetHeldTpUseAnimation(activeHotbarSlot, forEntity);
            if (baseAnimation != null) return baseAnimation;

            if (IsUsingItem(forEntity) && GetToolForBlockSelection(GetBlockSelection(forEntity)) == EnumTool.Shovel)
            {
                return ShovelUseAnimation;
            }

            return baseAnimation;
        }

        /// <summary>Updates the third-person hand transform to match the tool currently in use.</summary>
        public override void OnBeforeRender(ICoreClientAPI capi, ItemStack itemstack, EnumItemRenderTarget target, ref ItemRenderInfo renderinfo)
        {
            base.OnBeforeRender(capi, itemstack, target, ref renderinfo);

            if (target != EnumItemRenderTarget.HandTp && target != EnumItemRenderTarget.HandTpOff) return;

            ModelTransform transform = GetMiningTool(renderinfo.InSlot) switch
            {
                EnumTool.Axe => axeTpHandTransform,
                EnumTool.Shovel => shovelTpHandTransform,
                _ => null
            };

            if (transform != null) renderinfo.Transform = transform;
        }

        /// <summary>Runs normal mining-speed calculation with optional Ardyn and Journeyman perks.</summary>
        public override float GetMiningSpeed(IItemStack itemstack, BlockSelection blockSel, Block block, IPlayer forPlayer)
        {
            using var toolContext = XSkillsCompatibility.ForTarget(this, block, forPlayer?.Entity?.World, blockSel?.Position);
            using var ardynTool = ArdynWorkCompatibility.ForBlock(api, this, block);
            float speed = base.GetMiningSpeed(itemstack, blockSel, block, forPlayer);
            return speed * JourneymanWorkCompatibility.SpeedMultiplier(api, forPlayer,
                block.GetBlockMaterial(api.World.BlockAccessor, blockSel.Position));
        }

        /// <summary>Applies material-specific animation and scales breaking time for patterns and trees.</summary>
        public override float OnBlockBreaking(IPlayer player, BlockSelection blockSel, ItemSlot itemSlot, float remainingResistance, float dt, int counter)
        {
            using var toolContext = XSkillsCompatibility.ForBlock(itemSlot,
                player?.Entity?.World?.BlockAccessor.GetBlock(blockSel.Position), player?.Entity?.World, blockSel.Position);
            if (api.Side == EnumAppSide.Client)
            {
                EnsureMiningAnimation(player.Entity, ToolForMaterial(GetBlockMaterial(player.Entity.World, blockSel)));
            }

            int mode = EffectiveMiningMode(itemSlot, player);
            if (mode != 0 && player?.Entity?.World is { } world && itemSlot.Itemstack is { } stack &&
                !MiningPatterns.IsNaturalTrunk(world.BlockAccessor.GetBlock(blockSel.Position)))
            {
                float timeMultiplier = PatternTimeMultiplier(world, player, itemSlot, stack, blockSel, mode);
                return base.OnBlockBreaking(player, blockSel, itemSlot, remainingResistance, dt / timeMultiplier, counter);
            }

            veinTiming = null;
            if (!IsTreeMaterial(GetBlockMaterial(player?.Entity?.World, blockSel)))
            {
                return base.OnBlockBreaking(player, blockSel, itemSlot, remainingResistance, dt, counter);
            }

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

        /// <summary>Dispatches normal block breaking, pattern mining, or tree felling for the completed action.</summary>
        public override bool OnBlockBrokenWith(IWorldAccessor world, Entity byEntity, ItemSlot itemslot, BlockSelection blockSel, float dropQuantityMultiplier = 1)
        {
            if (EffectiveMiningMode(itemslot, (byEntity as EntityPlayer)?.Player) != 0 && !MiningPatterns.IsNaturalTrunk(world.BlockAccessor.GetBlock(blockSel.Position)))
                return BreakPattern(world, byEntity, itemslot, blockSel, dropQuantityMultiplier);
            using var toolContext = XSkillsCompatibility.ForBlock(itemslot,
                world.BlockAccessor.GetBlock(blockSel.Position), world, blockSel.Position);
            if (!IsTreeMaterial(GetBlockMaterial(world, blockSel)))
            {
                return BreakSingleBlock(world, byEntity, itemslot, blockSel, dropQuantityMultiplier);
            }

            IPlayer byPlayer = null;
            if (byEntity is EntityPlayer player) byPlayer = byEntity.World.PlayerByUid(player.PlayerUID);

            double windspeed = api.ModLoader.GetModSystem<WeatherSystemBase>()?.WeatherDataSlowAccess.GetWindSpeed(byEntity.Pos.XYZ) ?? 0;

            Stack<BlockPos> foundPositions = FindTree(world, blockSel.Position, out int _, out int woodTier);

            if (foundPositions.Count == 0)
            {
                return BreakSingleBlock(world, byEntity, itemslot, blockSel, dropQuantityMultiplier);
            }

            EnumItemDamageSource[] damagedBy = GetDamagedBy(itemslot);
            bool damageable = damagedBy != null && damagedBy.Contains(EnumItemDamageSource.BlockBreaking);

            float leavesMul = 1;
            float leavesBranchyMul = 0.8f;
            int blocksbroken = 0;
            var levelUp = world.Side == EnumAppSide.Server && byPlayer != null
                ? api.ModLoader.GetModSystem<LevelUpCompatibility>() : null;
            var ardyn = ArdynExperience.ForAction(world, byPlayer);
            var serverPlayer = byPlayer as IServerPlayer;
            var journeyman = world.Side == EnumAppSide.Server && serverPlayer != null
                ? api.ModLoader.GetModSystem<JourneymanSkillsCompatibility>() : null;
            var journeymanWork = world.Side == EnumAppSide.Server && serverPlayer != null
                ? api.ModLoader.GetModSystem<JourneymanWorkCompatibility>() : null;
            var prosequor = world.Side == EnumAppSide.Server && serverPlayer != null
                ? api.ModLoader.GetModSystem<ProsequorCompatibility>() : null;
            var journeymanTree = journeyman?.BeginTree(serverPlayer, blockSel,
                blockSel.Block?.Id ?? world.BlockAccessor.GetBlock(blockSel.Position).Id);
            bool felledLog = false;
            bool felledNaturalLog = false;

            bool axeHasDurability = true;
            while (foundPositions.Count > 0)
            {
                BlockPos pos = foundPositions.Pop();

                Block block = world.BlockAccessor.GetBlock(pos);
                using var treeToolContext = XSkillsCompatibility.ForBlock(itemslot, block, world, pos);

                bool isLog = block.BlockMaterial == EnumBlockMaterial.Wood;
                if (isLog && !axeHasDurability) continue;

                blocksbroken++;
                bool isBranchy = block.Code.Path.Contains("branchy");
                bool isLeaves = block.BlockMaterial == EnumBlockMaterial.Leaves;

                var activity = ardyn?.TreeActivity(block, pos);
                float targetDrops = isLeaves ? leavesMul : isBranchy ? leavesBranchyMul : 1f;
                targetDrops = journeymanWork?.ApplyYield(byPlayer, block, pos, EnumTool.Axe, targetDrops) ?? targetDrops;
                using (var prosequorBlock = isLog
                    ? prosequor?.BeginBlock(world, byPlayer, block, pos, EnumTool.Axe) : null)
                {
                    world.BlockAccessor.BreakBlock(pos, byPlayer, targetDrops);
                    prosequorBlock?.Complete();
                }
                if ((activity != null || isLog && (journeymanTree != null || levelUp != null && !felledLog)) &&
                    world.BlockAccessor.GetBlock(pos).Id != block.Id)
                {
                    if (isLog)
                    {
                        felledLog = true;
                        journeymanTree?.RecordRemovedLog(pos, block);
                    }
                    if (activity == "treeLog") felledNaturalLog = true;
                    if (activity != null) ardyn?.Award(byPlayer, activity, block, EnumTool.Axe);
                }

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
                    ItemStack damagedStack = itemslot.Itemstack;
                    int amount = XSkillsCompatibility.TreeDamageAmount(this, world, byEntity, itemslot);
                    if (amount > 0)
                    {
                        using (JourneymanWorkCompatibility.ForBlock(api, this, EnumTool.Axe))
                        using (ArdynWorkCompatibility.ForBlock(api, this, block, byEntity, ardyn?.TreeWorkerField))
                            DamageItem(world, byEntity, itemslot, amount);
                        XSkillsCompatibility.AfterTreeDamage(this, block, world, byEntity, itemslot, damagedStack);
                    }
                    if (itemslot.Itemstack == null) axeHasDurability = false;
                }

                if (isLeaves && leavesMul > 0.03f) leavesMul *= 0.85f;
                if (isBranchy && leavesBranchyMul > 0.015f) leavesBranchyMul *= 0.7f;
            }

            if (felledLog) levelUp?.OnTreeFelled(byPlayer);
            if (journeymanTree != null) journeyman?.OnTreeFelled(serverPlayer, blockSel, journeymanTree);
            if (felledNaturalLog) ardyn?.AdvanceRhythm(byEntity, "wood", 10, 30);

            if (blocksbroken > 35 && axeHasDurability)
            {
                api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/treefell"), blockSel.Position, -0.25, byPlayer, false, 32, GameMath.Clamp(blocksbroken / 100f, 0.25f, 1));
            }

            return true;
        }

        /// <summary>Uses the normal single-block break and reports eligible digging to Ardyn.</summary>
        private bool BreakSingleBlock(IWorldAccessor world, Entity entity, ItemSlot slot, BlockSelection selection, float drops)
        {
            var player = (entity as EntityPlayer)?.Player;
            var ardyn = ArdynExperience.ForAction(world, player);
            var block = world.BlockAccessor.GetBlock(selection.Position);
            using var ardynTool = ArdynWorkCompatibility.ForBlock(api, this, block);
            var tool = ToolForMaterial(block.GetBlockMaterial(world.BlockAccessor, selection.Position));
            using var fortunateTool = KrpgEnchantmentCompatibility.ForBlock(api, slot.Itemstack, tool);
            using var journeymanTool = JourneymanWorkCompatibility.ForBlock(api, this, tool);
            if (world.Side == EnumAppSide.Server)
                drops = api.ModLoader.GetModSystem<JourneymanWorkCompatibility>()
                    ?.ApplyYield(player, block, selection.Position, tool, drops) ?? drops;
            bool digging = player != null && ardyn?.IsDiggingTarget(block, selection.Position) == true;
            bool result;
            using (var prosequorBlock = api.ModLoader.GetModSystem<ProsequorCompatibility>()
                ?.BeginBlock(world, player, block, selection.Position, tool))
            {
                result = base.OnBlockBrokenWith(world, entity, slot, selection, drops);
                prosequorBlock?.Complete();
            }
            if (digging && player != null && world.BlockAccessor.GetBlock(selection.Position).Id != block.Id)
                ardyn?.OnDiggingBlockBroken(player, block);
            return result;
        }

        /// <summary>
        /// Collects connected tree blocks for felling and calculates their combined cutting resistance.
        /// WoodTier is 3 for softwoods (Janka hardness up to about 1000), 4 for temperate hardwoods (Janka hardness 1000-2000), 5 for tropical hardwoods (Janka hardness 2000-3000), and 6 for ebony (Janka hardness over 3000)
        /// </summary>
        /// <param name="world">The world containing the tree.</param>
        /// <param name="startPos">The log where the felling search starts.</param>
        /// <param name="resistance">The total resistance contributed by leaves, branches, and logs.</param>
        /// <param name="woodTier">The cutting tier of the starting log.</param>
        /// <returns>The tree blocks in felling order.</returns>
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

        /// <summary>Examines adjacent tree blocks and queues eligible logs and leaves for the felling search.</summary>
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
}
