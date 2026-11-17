using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using HarmonyLib;
using paxelvanilla.src.item;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

internal static class Program
{
    private static Type Bridge = null!;
    private static int checks;

    private static void Main()
    {
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            string game = Environment.GetEnvironmentVariable("VINTAGE_STORY")!;
            string? path = new[] { game, Path.Combine(game, "Lib"), Path.Combine(game, "Mods") }
                .Select(dir => Path.Combine(dir, name.Name + ".dll")).FirstOrDefault(File.Exists);
            return path == null ? null : context.LoadFromAssemblyPath(path);
        };
        Run();
    }

    private static object? Call(string name, params object?[] args) =>
        Bridge.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, args);

    private static IDisposable? Context(ItemSlot slot, Block block) =>
        (IDisposable?)Call("ForBlock", slot, block, null, null);

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
        Console.WriteLine("PASS: " + message);
    }

    private static ICoreAPI Api(bool enabled)
    {
        IModLoader loader = DispatchProxy.Create<IModLoader, StubProxy>();
        ((StubProxy)(object)loader).Handle = (method, args) => method.Name == "IsModEnabled"
            ? enabled && args?[0] is string id && (id == "xskillsfork" || id == "xlibfork")
            : null;
        ILogger logger = DispatchProxy.Create<ILogger, StubProxy>();
        ((StubProxy)(object)logger).Handle = (method, args) =>
        {
            if (method.Name.Contains("Warning")) throw new InvalidOperationException("Unexpected compatibility warning: " + args?[0]);
            return null;
        };
        ICoreAPI api = DispatchProxy.Create<ICoreAPI, StubProxy>();
        ((StubProxy)(object)api).Handle = (method, _) => method.Name switch
        {
            "get_ModLoader" => loader,
            "get_Logger" => logger,
            _ => null
        };
        return api;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run()
    {
        Bridge = typeof(ItemPaxelMT).Assembly.GetType("paxelvanilla.src.compat.XSkillsCompatibility", true)!;
        Check(!(bool)Call("Acquire", Api(false))!, "no patches are acquired without optional mods");
        var paxel = new ItemPaxelMT { Tool = EnumTool.Pickaxe, Code = new AssetLocation("paxelvanilla:paxel-copper") };
        var stack = new ItemStack(paxel);
        var slot = new DummySlot(stack);
        var wood = new Block { BlockMaterial = EnumBlockMaterial.Wood };
        var soil = new Block { BlockMaterial = EnumBlockMaterial.Soil };
        var stone = new Block { BlockMaterial = EnumBlockMaterial.Stone };
        Check(Context(slot, wood) == null, "contexts stay disabled without optional mods");

        var native = new Harmony("paxelvanilla.compat.tests.native");
        try
        {
            Check((bool)Call("Acquire", Api(true))!, "optional integration installs against compiled fixture methods");
            Check((bool)Call("Acquire", Api(true))!, "client and server share the integration lifecycle");
            var speed = new XLib.XEffects.XLibToolBehavior(paxel);
            var momentum = new XSkills.CollectingBehavior();
            var durability = new XSkills.XSkillsToolBehavior();
            Check(speed.GetMiningSpeed() == EnumTool.Pickaxe, "unscoped reads keep the declared tool");

            using (Context(slot, wood))
            {
                float dt = 1;
                XLib.XEffects.BlockOnGettingBrokenPatch.Prefix(null!, slot, ref dt);
                Check(dt == 3 && speed.GetMiningSpeed() == EnumTool.Axe, "wood selects axe for speed and nullable field-address reads");
                Check(momentum.OnBlockBroken(slot, EnumTool.Axe) == EnumTool.Axe, "forestry momentum avoids the old shovel fallback");
                Check(durability.OnDamageItem(slot) == "forestry", "log durability uses the forestry skill");
                using (Context(slot, soil))
                {
                    Check(speed.GetMiningSpeed() == EnumTool.Shovel && durability.OnDamageItem(slot) == "digging",
                        "nested soil work uses digging");
                }
                Check(speed.GetMiningSpeed() == EnumTool.Axe, "nested contexts restore the previous tool");
                Check(paxel.Tool == EnumTool.Pickaxe, "shared item definition remains unchanged");
                var normal = new Item { Tool = EnumTool.Hammer };
                Check(new XLib.XEffects.XLibToolBehavior(normal).GetMiningSpeed() == EnumTool.Hammer,
                    "non-Paxel tools are unaffected inside a Paxel context");
            }
            Check(speed.GetMiningSpeed() == EnumTool.Pickaxe, "completed contexts do not leak into later actions");
            using (Context(slot, stone)) Check(durability.OnDamageItem(slot) == "mining", "stone retains mining bonuses");

            var errors = new ConcurrentQueue<Exception>();
            using (var barrier = new Barrier(2))
            {
                Thread Worker(Block block, EnumTool expected) => new(() =>
                {
                    try
                    {
                        using (Context(slot, block))
                        {
                            if (!barrier.SignalAndWait(TimeSpan.FromSeconds(5))) throw new TimeoutException("Concurrent context setup");
                            if (speed.GetMiningSpeed() != expected || paxel.Tool != EnumTool.Pickaxe)
                                throw new InvalidOperationException("Cross-thread tool leakage");
                            if (!barrier.SignalAndWait(TimeSpan.FromSeconds(5))) throw new TimeoutException("Concurrent context cleanup");
                        }
                    }
                    catch (Exception exception) { errors.Enqueue(exception); }
                });
                Thread a = Worker(wood, EnumTool.Axe), b = Worker(soil, EnumTool.Shovel);
                a.Start(); b.Start(); a.Join(); b.Join();
            }
            Check(errors.IsEmpty, "simultaneous contexts sharing one item definition stay isolated");

            try { wood.OnGettingBroken(null!, new BlockSelection { Position = new BlockPos(0, 0, 0) }, slot, 1, 1, 0); }
            catch (NullReferenceException) { }
            Check(XLib.XEffects.BlockOnGettingBrokenPatch.LastTool == EnumTool.Axe && speed.GetMiningSpeed() == EnumTool.Pickaxe,
                "block prefix runs before xLib and its finalizer restores context after exceptions");

            stack.Attributes.SetInt("durability", 10);
            Call("AfterTreeDamage", paxel, wood, null, null, slot, stack);
            Check(XSkills.CollectibleObjectPatch.Refunds == 0, "tree hook does not run before xSkills activates its native patch");
            native.Patch(AccessTools.Method(typeof(CollectibleObject), nameof(CollectibleObject.OnBlockBrokenWith)),
                prefix: new HarmonyMethod(typeof(XSkills.CollectibleObjectPatch), "Prefix"),
                postfix: new HarmonyMethod(typeof(XSkills.CollectibleObjectPatch), "Postfix"));
            Call("AfterTreeDamage", paxel, wood, null, null, slot, stack);
            Check(XSkills.CollectibleObjectPatch.Refunds == 1 && stack.Attributes.GetInt("durability") == 11,
                "tree durability binds late and invokes the original hook exactly once");
            slot.Itemstack = new ItemStack(paxel);
            Call("AfterTreeDamage", paxel, wood, null, null, slot, stack);
            Check(XSkills.CollectibleObjectPatch.Refunds == 1, "destroyed tools do not refund durability onto replacement stacks");

            Call("Release");
            using (Context(slot, wood)) Check(speed.GetMiningSpeed() == EnumTool.Axe, "one side unloading keeps the other side working");
            Call("Release");
            Check(Context(slot, wood) == null && speed.GetMiningSpeed() == EnumTool.Pickaxe,
                "last release removes patches and disables contexts");
            Check((bool)Call("Acquire", Api(true))!, "integration can be installed again after unloading");
            using (Context(slot, wood)) Check(speed.GetMiningSpeed() == EnumTool.Axe, "reloaded integration resolves tools correctly");
            Call("Release");
        }
        finally
        {
            Call("Release");
            Call("Release");
            native.UnpatchAll(native.Id);
        }
        Console.WriteLine($"All {checks} compatibility checks passed.");
    }
}

public class StubProxy : DispatchProxy
{
    public System.Func<MethodInfo, object?[]?, object?> Handle = (_, _) => null;
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Handle(targetMethod!, args);
}
