using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using paxelvanilla.src.config;
using paxelvanilla.src.item;

internal static class MiningTargetChecks
{
    private static T Proxy<T>(System.Func<MethodInfo, object?[]?, object?> handle) where T : class
    {
        T proxy = DispatchProxy.Create<T, StubProxy>();
        ((StubProxy)(object)proxy).Handle = handle;
        return proxy;
    }

    public static void Run()
    {
        var notifications = new List<BlockPos>();
        var notifier = Proxy<IBlockAccessor>((method, args) =>
        {
            if (method.Name == "TriggerNeighbourBlockUpdate") notifications.Add(((BlockPos)args![0]!).Copy());
            return null;
        });
        var first = new BlockPos(0, 0, 0);
        var second = new BlockPos(1, 0, 0);
        MiningPatterns.UpdateNeighbours(notifier, new[] { first, second, first.Copy() });
        if (notifications.Count != 2 || !notifications.Contains(first) || !notifications.Contains(second))
            throw new Exception("Neighbour updates must cover each changed position exactly once");
        Console.WriteLine("PASS: every changed block triggers a neighbour update without duplicate notifications");
        var blocks = new Dictionary<BlockPos, Block>();
        var denied = new HashSet<BlockPos>();
        var unloaded = new HashSet<BlockPos>();
        var chunk = Proxy<IWorldChunk>((_, _) => null);
        var air = new Block { BlockId = 0, BlockMaterial = EnumBlockMaterial.Air };
        var access = Proxy<IBlockAccessor>((method, args) => method.Name switch
        {
            "GetBlock" => blocks.GetValueOrDefault((BlockPos)args![0]!, air),
            "GetChunkAtBlockPos" => unloaded.Contains((BlockPos)args![0]!) ? null : chunk,
            _ => null
        });
        var claims = Proxy<ILandClaimAPI>((method, args) => method.Name == "TestAccess"
            ? denied.Contains((BlockPos)args![1]!) ? EnumWorldAccessResponse.LandClaimed : EnumWorldAccessResponse.Granted : null);
        var loader = Proxy<IModLoader>((_, _) => null);
        var api = Proxy<ICoreAPI>((method, _) => method.Name == "get_ModLoader" ? loader : null);
        var world = Proxy<IWorldAccessor>((method, _) => method.Name switch
        {
            "get_BlockAccessor" => access, "get_Claims" => claims, "get_Api" => api, _ => null
        });
        // IPlayer has internal interface members and cannot be a DispatchProxy.
        // Vein traversal only passes the player to our claims stub; it never reads it.
        var player = (IPlayer)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(
            Type.GetType("Vintagestory.Server.ServerPlayer, VintagestoryLib", true)!);
        var tool = new Item { Durability = 100, ToolTier = 5, MiningSpeed = new() { [EnumBlockMaterial.Ore] = 5 } };
        var slot = new DummySlot(new ItemStack(tool));
        for (int x = 0; x <= 25; x++) blocks[new BlockPos(x, 0, 0)] =
            new Block { BlockId = 1, BlockMaterial = EnumBlockMaterial.Ore, Code = new AssetLocation("test:ore-copper") };
        blocks[new BlockPos(0, 3, 0)] = blocks[new BlockPos(0, 0, 0)];
        blocks[new BlockPos(0, 1, 0)] = new Block { BlockId = 2, BlockMaterial = EnumBlockMaterial.Ore, Code = new AssetLocation("test:ore-iron") };
        var selection = new BlockSelection { Position = new BlockPos(0, 0, 0), Face = BlockFacing.NORTH };
        List<BlockPos> Targets(int radius = 20, int count = 256) => MiningPatterns.Targets(world, player, slot, selection, 5,
            new MiningModeConfig { VeinRadius = radius, VeinMaxBlocks = count });
        void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS: " + name); }
        Check(Targets().Count == 21, "vein traversal excludes different and disconnected ores and respects the radius");
        Check(Targets(2).Count == 3, "vein traversal includes the spherical boundary");
        Check(Targets(20, 2).Count == 2, "vein block cap includes the start block");
        denied.Add(new BlockPos(5, 0, 0));
        Check(Targets().Count == 5, "protected ore is neither selected nor traversed");
        denied.Clear();
        unloaded.Add(new BlockPos(4, 0, 0));
        Check(Targets().Count == 4, "unloaded terrain is neither selected nor traversed");
        unloaded.Clear();
        tool.SetDurability(slot.Itemstack!, 1);
        Check(Targets().Count == 1, "remaining durability bounds the vein target budget");
        denied.Add(selection.Position);
        Check(Targets().Count == 0, "a protected root cancels the entire pattern");
    }
}
