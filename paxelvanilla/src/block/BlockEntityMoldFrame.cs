using System;
using System.Linq;
using System.Text;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace paxelvanilla.src.block;

/// <summary>A native tool mold's casting rules, without independent world ticks or renderers.</summary>
public sealed class FrameMold : BlockEntityToolMold
{
    public ItemStack Mold = null!;
    public void Attach(ICoreAPI api, BlockPos pos)
    {
        Api = api;
        Pos = pos;
        Block = Mold.Block;
        requiredUnits = Block.Attributes["requiredUnits"].AsInt(300);
        fillHeight = Block.Attributes["fillHeight"].AsFloat(2);
        breaksWhenFilled = Block.Attributes["breaksWhenFilled"].AsBool();
    }
    public int Capacity => requiredUnits;
    public float Height => fillHeight;
}

public class BlockEntityMoldFrame : BlockEntity, ILiquidMetalSink, ITemperatureSensitive
{
    public const int MaxMolds = 4;
    public readonly List<FrameMold> Molds = new();
    private readonly List<ToolMoldRenderer> renderers = new();
    private MeshData? mesh;
    private string? meshKey;
    private long nextFeedbackAt;

    private bool Blocked(string reason)
    {
        if (Api is ICoreClientAPI client)
        {
            long now = client.World.ElapsedMilliseconds;
            if (now >= nextFeedbackAt)
            {
                nextFeedbackAt = now + 2000;
                client.TriggerIngameError(this, "paxelvanilla:moldframe-" + reason,
                    Lang.Get("paxelvanilla:moldframe-error-" + reason));
            }
        }
        return true;
    }

    internal static string? RemovalError(FrameMold mold) => mold.FillLevel > 0 ? "metal"
        : mold.IsHot ? "cool" : null;

    internal static string? CollectionError(FrameMold mold) => !mold.IsFull ? "incomplete"
        : !mold.IsHardened ? "cool" : null;
    public int Count => Molds.Count;
    public float MeshAngle { get; private set; }
    public static float PlacementAngle(float yaw) => (float)(Math.Round(yaw / (Math.PI / 2)) * (Math.PI / 2));
    public void SetOrientation(float yaw)
    {
        MeshAngle = PlacementAngle(yaw);
        Changed();
    }
    public float ExposedTemperature => Count == 0 ? 0 : Molds[Count - 1].Temperature;
    public bool IsHot => ExposedTemperature >= 200;

    public void CoolNow(float amountRel, OnStackToCool onStackToCoolCallback)
    {
        if (Api.Side != EnumAppSide.Server || Count == 0) return;
        var top = Molds[Count - 1];
        if (top.MetalContent == null) return;
        top.CoolNow(amountRel, onStackToCoolCallback);
        if (top.Shattered)
        {
            // Native thermal shock turns the remaining cooled metal into recoverable bits.
            foreach (var drop in top.GetStateAwareMold() ?? Array.Empty<ItemStack>())
                Api.World.SpawnItemEntity(drop, Pos.ToVec3d().Add(0.5, 0.5, 0.5));
            foreach (var drop in top.GetStateAwareMoldedStacks() ?? Array.Empty<ItemStack>())
                Api.World.SpawnItemEntity(drop, Pos.ToVec3d().Add(0.5, 0.5, 0.5));
            Molds.RemoveAt(Count - 1);
        }
        Changed();
    }
    public bool CanReceiveAny => Molds.Any(m => m.CanReceiveAny && !m.IsFull);
    public bool CanReceive(ItemStack metal) => Molds.Any(m => m.CanReceiveAny && m.CanReceive(metal));
    public void BeginFill(Vec3d hitPosition) { }

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        foreach (var mold in Molds) mold.Attach(api, Pos);
        Rebuild();
        RegisterGameTickListener(_ => UpdateRenderers(), 50);
    }

    public override void OnBlockPlaced(ItemStack? stack = null)
    {
        base.OnBlockPlaced(stack);
        if (stack?.Attributes["paxelMolds"] is ITreeAttribute contents)
            ReadContents(contents, Api.World);
        // Legacy visual variants represented the number of empty molds.
        else if (int.TryParse(Block.Variant["type"]?.Replace("mold", ""), out int count))
        {
            for (int i = 0; i < Math.Min(count, MaxMolds); i++)
            {
                var block = Api.World.GetBlock(new AssetLocation("paxelvanilla", "toolmold-" + Block.Variant["color"] + "-fired-paxel"));
                if (block != null) Molds.Add(new FrameMold { Mold = new ItemStack(block) });
            }
            foreach (var mold in Molds) mold.Attach(Api, Pos);
        }
        Rebuild();
        MarkDirty(true);
    }

    public bool Interact(IPlayer player, BlockSelection selection)
    {
        ItemSlot slot = player.InventoryManager.ActiveHotbarSlot;
        int index = SelectedMoldIndex(selection);
        if (player.Entity.Controls.CtrlKey)
        {
            if (!slot.Empty || index < 0) return false;
            var mold = Molds[index];
            if (RemovalError(mold) is string removalError) return Blocked(removalError);
            if (Api.Side == EnumAppSide.Server)
            {
                if (TryRemoveMold(index, out var removed)) Give(player, removed!);
            }
            return true;
        }
        if (slot.Itemstack?.Block is BlockToolMold block && block.Code.Domain == "paxelvanilla"
            && block.Variant["materialtype"] == "fired" && block.Variant["tooltype"] == "paxel")
        {
            if (Count >= MaxMolds) return Blocked("full");
            if (Api.Side == EnumAppSide.Server)
            {
                var mold = new FrameMold { Mold = slot.TakeOut(1) };
                mold.Attach(Api, Pos);
                Molds.Add(mold);
                slot.MarkDirty();
                Changed();
            }
            return true;
        }
        if (player.Entity.Controls.ShiftKey || !slot.Empty || index < 0) return false;
        var target = Molds[index];
        if (CollectionError(target) is string collectionError) return Blocked(collectionError);
        if (Api.Side == EnumAppSide.Server)
        {
            ItemStack[]? drops = target.GetStateAwareMoldedStacks();
            if (drops == null || drops.Length == 0) return false;
            foreach (var drop in drops) Give(player, drop);
            if (target.BreaksWhenFilled) Molds.RemoveAt(index);
            else { target.MetalContent = null!; target.FillLevel = 0; }
            Changed();
        }
        return true;
    }

    public bool TryRemoveMold(int index, out ItemStack? removed)
    {
        removed = null;
        if (index < 0 || index >= Count) return false;
        var mold = Molds[index];
        if (mold.FillLevel > 0 || mold.IsHot) return false;
        removed = mold.Mold.Clone();
        Molds.RemoveAt(index);
        Changed();
        return true;
    }

    private void Give(IPlayer player, ItemStack stack)
    {
        if (!player.InventoryManager.TryGiveItemstack(stack))
            Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(0.5, 0.5, 0.5));
    }

    public void ReceiveLiquidMetal(ItemStack metal, ref int amount, float temperature)
    {
        if (amount <= 0) return;
        int before = amount;
        foreach (var mold in Molds)
        {
            if (amount <= 0) break;
            if (mold.CanReceiveAny && mold.CanReceive(metal))
                mold.ReceiveLiquidMetal(metal, ref amount, temperature);
        }
        if (before != amount && Api.Side == EnumAppSide.Server) MarkDirty();
    }
    public void OnPourOver() => Changed();
    private void Changed() { Rebuild(); MarkDirty(true); }

    public void WriteContents(ITreeAttribute tree)
    {
        tree.SetInt("count", Count);
        for (int i = 0; i < Count; i++)
        {
            var entry = new TreeAttribute();
            entry.SetItemstack("mold", Molds[i].Mold);
            Molds[i].ToTreeAttributes(entry);
            tree["mold" + i] = entry;
        }
    }

    public void ReadContents(ITreeAttribute tree, IWorldAccessor world)
    {
        Molds.Clear();
        for (int i = 0; i < Math.Clamp(tree.GetInt("count"), 0, MaxMolds); i++)
        {
            if (tree["mold" + i] is not ITreeAttribute entry) continue;
            var stack = entry.GetItemstack("mold");
            if (stack == null || !stack.ResolveBlockOrItem(world) || stack.Block is not BlockToolMold) continue;
            var mold = new FrameMold { Mold = stack, Block = stack.Block };
            mold.FromTreeAttributes(entry, world);
            if (Api != null) mold.Attach(Api, Pos);
            Molds.Add(mold);
        }
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetFloat("frameAngle", MeshAngle);
        WriteContents(tree);
    }
    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor world)
    {
        base.FromTreeAttributes(tree, world);
        MeshAngle = tree.GetFloat("frameAngle");
        ReadContents(tree, world);
        if (Api != null)
        {
            Rebuild();
            if (Api.Side == EnumAppSide.Client) Api.World.BlockAccessor.MarkBlockDirty(Pos);
        }
    }

    public override void GetBlockInfo(IPlayer player, StringBuilder text)
    {
        base.GetBlockInfo(player, text);
        int selected = SelectedMoldIndex(player?.CurrentBlockSelection);
        if (selected >= 0)
        {
            AppendMoldInfo(player!, text, selected, true);
            return;
        }
        for (int i = 0; i < Count; i++)
            AppendMoldInfo(player!, text, i, false);
    }

    public int SelectedMoldIndex(BlockSelection? selection)
    {
        if (selection?.Position == null || !selection.Position.Equals(Pos)) return -1;
        int index = selection.SelectionBoxIndex - 1;
        return index >= 0 && index < Count ? index : -1;
    }

    private void AppendMoldInfo(IPlayer player, StringBuilder text, int index, bool selected)
    {
        string heading = Lang.Get("paxelvanilla:moldframe-info-slot", index + 1, Count, Molds[index].Mold.GetName());
        text.AppendLine(selected ? "<strong>" + heading + "</strong>" : heading);
        Molds[index].GetBlockInfo(player, text);
    }

    public override void OnStoreCollectibleMappings(Dictionary<int, AssetLocation> blocks, Dictionary<int, AssetLocation> items)
    {
        base.OnStoreCollectibleMappings(blocks, items);
        foreach (var mold in Molds)
        {
            mold.Mold.Collectible.OnStoreCollectibleMappings(Api.World, new DummySlot(mold.Mold), blocks, items);
            mold.OnStoreCollectibleMappings(blocks, items);
        }
    }

    public override void OnLoadCollectibleMappings(IWorldAccessor world, Dictionary<int, AssetLocation> blocks,
        Dictionary<int, AssetLocation> items, int seed, bool resolveImports)
    {
        base.OnLoadCollectibleMappings(world, blocks, items, seed, resolveImports);
        Molds.RemoveAll(m => !m.Mold.FixMapping(blocks, items, world));
        foreach (var mold in Molds)
        {
            mold.Attach(Api, Pos);
            mold.OnLoadCollectibleMappings(world, blocks, items, seed, resolveImports);
        }
        Rebuild();
    }

    private void Rebuild()
    {
        if (Api is not ICoreClientAPI client) return;
        string key = Block.Code + ":" + MeshAngle + ":" + string.Join(",", Molds.Select(m => m.Mold.Collectible.Code));
        if (mesh != null && meshKey == key) { UpdateRenderers(); return; }
        mesh = null;
        meshKey = key;
        DisposeRenderers();
        var shape = Shape.TryGet(Api, new AssetLocation("paxelvanilla", $"shapes/block/metal/moldframe/mold{Count}.json")).Clone();
        Remap(shape.Elements, -1);
        client.Tesselator.TesselateShape("paxel-mold-frame", shape, out mesh, new FrameTextures(client, Block, Molds));
        for (int i = 0; i < Count; i++)
        {
            Molds[i].MeshAngle = MeshAngle;
            var renderer = new ToolMoldRenderer(Molds[i], client, new[] { new Cuboidf(2, 0, 2, 14, 0, 14) });
            renderers.Add(renderer);
            client.Event.RegisterRenderer(renderer, EnumRenderStage.Opaque, "paxel-mold-frame");
        }
        UpdateRenderers();
    }

    private static void Remap(ShapeElement[]? elements, int index)
    {
        if (elements == null) return;
        foreach (var element in elements)
        {
            int own = index;
            if (element.Name?.StartsWith("Mold") == true && int.TryParse(element.Name.Substring(4), out int n)) own = n - 1;
            if (own >= 0 && element.FacesResolved != null)
                for (int f = 0; f < element.FacesResolved.Length; f++)
                {
                    var face = element.FacesResolved[f];
                    if (face == null || (face.Texture != "other" && face.Texture != "floor")) continue;
                    // Shape.Clone shares face objects; never modify the cached asset.
                    element.FacesResolved[f] = new ShapeElementFace {
                        Texture = "slot" + own + face.Texture, Uv = face.Uv, Rotation = face.Rotation,
                        Enabled = face.Enabled, Glow = face.Glow, ReflectiveMode = face.ReflectiveMode,
                        WindMode = face.WindMode, WindData = face.WindData
                    };
                }
            Remap(element.Children, own);
        }
    }

    private void UpdateRenderers()
    {
        for (int i = 0; i < renderers.Count && i < Count; i++)
        {
            var mold = Molds[i];
            var renderer = renderers[i];
            // Keep the metal surface 0.1 model units below the mold rim to avoid overlapping faces.
            renderer.Level = mold.FillLevel == 0 ? 0 : 1.5233333f + 3 * i + mold.Height * mold.FillLevel / mold.Capacity;
            renderer.stack = mold.MetalContent;
            renderer.Temperature = Math.Min(1300, mold.Temperature);
            renderer.TextureName = mold.MetalContent == null ? null! : new AssetLocation("game", "block/metal/ingot/" + mold.MetalContent.Collectible.LastCodePart() + ".png");
        }
    }

    public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tesselator)
    {
        if (mesh != null)
        {
            float[] matrix = Mat4f.Create();
            Mat4f.Translate(matrix, matrix, 0.5f, 0, 0.5f);
            Mat4f.RotateY(matrix, matrix, MeshAngle);
            Mat4f.Translate(matrix, matrix, -0.5f, 0, -0.5f);
            pool.AddMeshData(mesh, matrix);
        }
        return true;
    }
    private void DisposeRenderers() { foreach (var renderer in renderers) renderer.Dispose(); renderers.Clear(); }
    public override void OnBlockRemoved() { DisposeRenderers(); base.OnBlockRemoved(); }
    public override void OnBlockUnloaded() { DisposeRenderers(); base.OnBlockUnloaded(); }

    private sealed class FrameTextures : ITexPositionSource
    {
        private readonly ITexPositionSource frame;
        private readonly ITexPositionSource[] molds;
        public Size2i AtlasSize { get; }
        public FrameTextures(ICoreClientAPI api, Block block, List<FrameMold> entries)
        {
            frame = api.Tesselator.GetTextureSource(block);
            molds = entries.Select(m => api.Tesselator.GetTextureSource(m.Mold.Block)).ToArray();
            AtlasSize = api.BlockTextureAtlas.Size;
        }
        public TextureAtlasPosition this[string code] => code.StartsWith("slot") && code.Length > 5
            && int.TryParse(code.Substring(4, 1), out int i) && i < molds.Length
                ? molds[i][code.Substring(5)]! : frame[code]!;
    }
}
