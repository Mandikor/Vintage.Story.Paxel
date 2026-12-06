using System;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using paxel.src.config;

namespace paxel.src.item;

/// <summary>Computes mining targets and validates which blocks a Paxel can break.</summary>
public static class MiningPatterns
{
    // Run after the whole pattern so support checks see the final geometry.
    // Keep the item hook for drops/XP/durability; do not break blocks a second time.
    /// <summary>Notifies neighbors of blocks changed after the complete pattern has been mined.</summary>
    public static void UpdateNeighbours(IBlockAccessor accessor, IEnumerable<BlockPos> changed)
    {
        foreach (BlockPos pos in new HashSet<BlockPos>(changed)) accessor.TriggerNeighbourBlockUpdate(pos);
    }

    // Offsets lie in the selected face, never behind it. Yaw selects the row on floors/ceilings.
    /// <summary>Builds the pattern offsets in the selected face using player yaw where needed.</summary>
    public static List<Vec3i> Offsets(int mode, BlockFacing face, float yaw)
    {
        Vec3i up = new(0, 1, 0), right = new(face.Normali.Z, 0, -face.Normali.X);
        if (face.Normali.Y != 0)
        {
            int direction = ((int)Math.Round(yaw / (Math.PI / 2)) % 4 + 4) % 4;
            up = direction switch { 0 => new(0, 0, 1), 1 => new(1, 0, 0), 2 => new(0, 0, -1), _ => new(-1, 0, 0) };
            right = new(up.Z, 0, -up.X);
        }
        var result = new List<Vec3i>();
        if (mode != 4) result.Add(new(0, 0, 0));
        int radius = mode == 4 ? 2 : 1;
        if (mode == 1) { result.Add(up); return result; }
        if (mode == 2) { result.Add(up); result.Add(new(-up.X, -up.Y, -up.Z)); return result; }
        if (mode != 3 && mode != 4) return result;
        for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                if (x == 0 && y == 0 || mode == 4 && (x + y) % 2 == 0) continue;
                result.Add(new(right.X * x + up.X * y, right.Y * x + up.Y * y, right.Z * x + up.Z * y));
            }
        return result;
    }

    /// <summary>Checks whether an offset falls within the inclusive spherical radius.</summary>
    public static bool InsideSphere(int x, int y, int z, int radius) => (long)x * x + (long)y * y + (long)z * z <= (long)radius * radius;

    /// <summary>Identifies natural trunks that should keep the normal tree-felling behavior.</summary>
    public static bool IsNaturalTrunk(Block block) => block.BlockMaterial == EnumBlockMaterial.Wood
        && (block.Variant?["type"] == "grown" || block.Code?.Path.StartsWith("log-grown-", StringComparison.Ordinal) == true
            || (block.Attributes?["treeFellingGroupCode"].AsString() != null
                && block.Attributes?["treeFellingGroupSpreadIndex"].AsInt() >= 2
                && block.Code?.Path.Contains("-placed-", StringComparison.Ordinal) != true));

    /// <summary>Gets the ore identity used to group matching blocks in a vein.</summary>
    private static string OreType(Block block) => block is BlockOre ore ? ore.OreName : block.Variant?["ore"] ?? block.Code.ToString();

    /// <summary>Checks the player's access, required tool and tier, and block restrictions.</summary>
    public static bool CanBreak(IWorldAccessor world, IPlayer player, ItemSlot slot, BlockPos pos, Block block)
    {
        if (block.Id == 0 || slot.Itemstack == null || world.BlockAccessor.GetChunkAtBlockPos(pos) == null) return false;
        if (world.Claims.TestAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak) != EnumWorldAccessResponse.Granted) return false;
        if (world.Api.ModLoader.GetModSystem<ModSystemBlockReinforcement>()?.IsReinforced(pos) == true) return false;
        EnumBlockMaterial material = block.GetBlockMaterial(world.BlockAccessor, pos);
        if (material is EnumBlockMaterial.Air or EnumBlockMaterial.Water or EnumBlockMaterial.Lava or EnumBlockMaterial.Mantle or EnumBlockMaterial.Meta) return false;
        int tier = block.GetRequiredMiningTier(world, pos);
        if (slot.Itemstack.Collectible.GetToolTier(slot) < tier) return false;
        var speeds = slot.Itemstack.Collectible.GetMiningSpeeds(slot);
        return tier <= 0 || speeds != null && speeds.ContainsKey(material);
    }

    /// <summary>Collects the targets for the selected mode, including bounded searches for connected ore.</summary>
    public static List<BlockPos> Targets(IWorldAccessor world, IPlayer player, ItemSlot slot, BlockSelection selection, int mode, MiningModeConfig config)
    {
        var result = new List<BlockPos>();
        if (selection?.Position == null || slot.Itemstack == null) return result;
        BlockPos start = selection.Position;
        Block root = world.BlockAccessor.GetBlock(start);
        if (!CanBreak(world, player, slot, start, root)) return result;
        if (IsNaturalTrunk(root)) { result.Add(start.Copy()); return result; }
        int budget = Math.Max(0, slot.Itemstack.Collectible.GetRemainingDurability(slot.Itemstack));
        if (budget == 0) return result;
        if (mode != 5)
        {
            EnumTool tool = ItemPaxel.ToolForMaterial(root.GetBlockMaterial(world.BlockAccessor, start));
            foreach (Vec3i offset in Offsets(mode, selection.Face ?? BlockFacing.NORTH, player.Entity.Pos.Yaw))
            {
                if (result.Count >= budget) break;
                BlockPos pos = start.AddCopy(offset.X, offset.Y, offset.Z);
                if (world.BlockAccessor.GetChunkAtBlockPos(pos) == null) continue;
                Block block = world.BlockAccessor.GetBlock(pos);
                if (offset.X != 0 || offset.Y != 0 || offset.Z != 0)
                {
                    if (IsNaturalTrunk(block) || block.EntityClass != null || ItemPaxel.ToolForMaterial(block.GetBlockMaterial(world.BlockAccessor, pos)) != tool) continue;
                }
                if (CanBreak(world, player, slot, pos, block)) result.Add(pos);
            }
            return result;
        }
        if (root.GetBlockMaterial(world.BlockAccessor, start) != EnumBlockMaterial.Ore) { result.Add(start.Copy()); return result; }
        string ore = OreType(root);
        var queue = new Queue<BlockPos>();
        var seen = new HashSet<BlockPos> { start.Copy() };
        queue.Enqueue(start.Copy());
        int limit = Math.Min(budget, config.VeinMaxBlocks);
        while (queue.Count > 0 && result.Count < limit)
        {
            BlockPos pos = queue.Dequeue();
            Block block = world.BlockAccessor.GetBlock(pos);
            if (block.GetBlockMaterial(world.BlockAccessor, pos) != EnumBlockMaterial.Ore || block.Code.Domain != root.Code.Domain || OreType(block) != ore || !CanBreak(world, player, slot, pos, block)) continue;
            result.Add(pos);
            if (result.Count == limit) break;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
            {
                BlockPos next = pos.AddCopy(x, y, z);
                if (!InsideSphere(next.X - start.X, next.Y - start.Y, next.Z - start.Z, config.VeinRadius) || !seen.Add(next)) continue;
                if (world.BlockAccessor.GetChunkAtBlockPos(next) != null) queue.Enqueue(next);
            }
        }
        return result;
    }
}
