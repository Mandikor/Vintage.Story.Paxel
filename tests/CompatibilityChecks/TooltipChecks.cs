using System.Globalization;
using System.Reflection;
using System.Text;
using Newtonsoft.Json.Linq;
using paxelvanilla.src.config;
using paxelvanilla.src.item;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

internal static class TooltipChecks
{
    private static T Proxy<T>(System.Func<MethodInfo, object?[]?, object?> handler) where T : class
    {
        var proxy = DispatchProxy.Create<T, StubProxy>();
        ((StubProxy)(object)proxy).Handle = handler;
        return proxy;
    }

    public static void Run()
    {
        void Check(bool condition, string message) { if (!condition) throw new Exception(message); Console.WriteLine("PASS: " + message); }
        string repo = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(repo, "paxelvanilla/assets")))
            repo = Directory.GetParent(repo)?.FullName ?? throw new Exception("Repository not found");
        var settings = new MiningModeConfig();
        var cache = new Dictionary<string, object> { ["paxelvanilla:mining-settings"] = settings };
        var loader = Proxy<IModLoader>((_, _) => null);
        var accessor = Proxy<IBlockAccessor>((_, _) => null);
        IWorldAccessor world = null!;
        var api = Proxy<ICoreAPI>((method, _) => method.Name switch {
            "get_ObjectCache" => cache, "get_ModLoader" => loader, "get_World" => world, "get_Side" => EnumAppSide.Server, _ => null
        });
        world = Proxy<IWorldAccessor>((method, _) => method.Name switch {
            "get_Api" => api, "get_Side" => EnumAppSide.Server, "get_BlockAccessor" => accessor, _ => null
        });
        var entries = new Dictionary<string, string>();
        var translation = Proxy<ITranslationService>((method, args) => method.Name switch {
            "HasTranslation" => true,
            "Get" => string.Format(CultureInfo.InvariantCulture, entries.GetValueOrDefault((string)args![0]!, (string)args[0]!), (object[])args[1]!),
            "GetMatching" or "GetMatchingIfExists" or "GetIfExists" => entries.GetValueOrDefault((string)args![0]!, (string)args[0]!),
            _ => null
        });
        string previousLocale = Lang.CurrentLocale;
        const string testLocale = "paxel-tooltip-tests";
        Lang.AvailableLanguages.Add(testLocale, translation);
        Lang.ChangeLanguage(testLocale);
        try
        {
            TestPaxel Tool(string material)
            {
                var tool = new TestPaxel { Code = new AssetLocation("paxelvanilla", "paxel-" + material), ItemId = 1,
                    Durability = 100, Tool = EnumTool.Pickaxe, LightHsv = new byte[3], CollectibleBehaviors = Array.Empty<CollectibleBehavior>() };
                tool.Attach(api);
                return tool;
            }
            ItemStack Stack(TestPaxel tool, int? mode)
            {
                var stack = new ItemStack(tool);
                if (mode != null) stack.Attributes.SetInt("paxelMiningMode", mode.Value);
                return stack;
            }
            string Render(TestPaxel tool, ItemStack stack, bool debug = false)
            {
                var text = new StringBuilder();
                tool.GetHeldItemInfo(new DummySlot(stack), text, world, debug);
                return text.ToString();
            }
            string Expected(int mode) => string.Format(CultureInfo.InvariantCulture, entries["paxelvanilla:tooltip-miningmode"],
                entries["paxelvanilla:mode-" + ItemPaxelMT.ModeNames[mode]]);
            foreach (string file in Directory.GetFiles(Path.Combine(repo, "paxelvanilla/assets/paxelvanilla/lang"), "*.json"))
            {
                entries = JObject.Parse(File.ReadAllText(file)).Properties().ToDictionary(p => p.Name, p => (string)p.Value!);
                string format = entries["paxelvanilla:tooltip-miningmode"];
                if (format.Split("{0}").Length != 2 || string.IsNullOrWhiteSpace(format.Replace("{0}", "")))
                    throw new Exception("Tooltip translation must contain exactly one mode placeholder: " + file);
                var iron = Tool("iron");
                for (int mode = 0; mode < 6; mode++)
                {
                    string text = Render(iron, Stack(iron, mode));
                    if (text.Split(Expected(mode)).Length != 2 || !text.Contains("Durability: 100 / 100"))
                        throw new Exception("Tooltip lost the native information or localized mode: " + file);
                }
                Check(true, Path.GetFileNameWithoutExtension(file) + ": all six tooltip modes use localized labels and retain native durability information");
            }
            foreach (var test in new[] { ("flint", 5), ("bone-andesite", 3), ("copper", 5), ("steel", -1), ("iron", int.MaxValue) })
            {
                var tool = Tool(test.Item1);
                var stack = Stack(tool, test.Item2);
                Check(Render(tool, stack).Contains(Expected(0)) && stack.Attributes.GetInt("paxelMiningMode") == test.Item2,
                    $"{test.Item1}: invalid or disallowed stored modes display single block without changing the item");
            }
            var shared = Tool("steel");
            var first = Stack(shared, 2);
            var second = Stack(shared, 5);
            shared.CollectibleBehaviors = new CollectibleBehavior[] { new HelpBehavior(shared) };
            var helpSlot = new DummySlot(second);
            var modes = shared.GetToolModes(helpSlot, null!, null!);
            Check(modes?.Length == 6 && shared.GetHeldInteractionHelp(helpSlot).Any(h => h.HotKeyCode == "toolmodeselect"),
                "enabled modes provide the selection list and F-key hint");
            Check(Render(shared, first).Contains(Expected(2)) && Render(shared, second).Contains(Expected(5)),
                "identical Paxel materials display the mode saved on each individual stack");
            Check(Render(shared, Stack(shared, null)).Contains(Expected(0)), "a Paxel without a saved mode displays single block");
            settings.Enabled = false;
            Check(shared.GetToolModes(helpSlot, null!, null!) == null,
                "disabled modes return the null value required to prevent the native F-key dialog, even after caching modes");
            var disabledHelp = shared.GetHeldInteractionHelp(helpSlot);
            Check(!disabledHelp.Any(h => h.HotKeyCode == "toolmodeselect") && disabledHelp.Any(h => h.ActionLangCode == "test-native-help"),
                "disabled modes hide the F-key hint while preserving other interaction help");
            Check(Render(shared, second).Contains(Expected(0)) && second.Attributes.GetInt("paxelMiningMode") == 5,
                "disabled mining modes display the effective single-block fallback without erasing the saved choice");
            settings.Enabled = true;
            Check(ReferenceEquals(modes, shared.GetToolModes(helpSlot, null!, null!))
                && shared.GetHeldInteractionHelp(helpSlot).Any(h => h.HotKeyCode == "toolmodeselect"),
                "re-enabling modes restores the cached selection and F-key hint");
            Check(Render(shared, second, true).Contains(Expected(5)), "debug tooltips retain the selected mining mode");
        }
        finally
        {
            Lang.ChangeLanguage(previousLocale);
            Lang.AvailableLanguages.Remove(testLocale);
        }
    }

    private sealed class TestPaxel : ItemPaxelMT
    {
        public void Attach(ICoreAPI core) => api = core;
    }

    private sealed class HelpBehavior(CollectibleObject collectible) : CollectibleBehavior(collectible)
    {
        public override Vintagestory.API.Client.WorldInteraction[] GetHeldInteractionHelp(ItemSlot slot, ref EnumHandling handling)
            => new[] { new Vintagestory.API.Client.WorldInteraction { ActionLangCode = "test-native-help" } };
    }
}
