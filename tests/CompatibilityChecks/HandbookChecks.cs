using System.Text.RegularExpressions;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;

internal static class HandbookChecks
{
    public static void Run()
    {
        string repo = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(repo, "paxelvanilla", "assets")))
            repo = Directory.GetParent(repo)?.FullName ?? throw new Exception("Repository not found");
        string assets = Path.Combine(repo, "paxelvanilla/assets/paxelvanilla");
        string titleKey = "paxelvanilla:moldframe-handbook-title", textKey = "paxelvanilla:moldframe-handbook-text";
        var frame = JObject.Parse(File.ReadAllText(Path.Combine(assets, "blocktypes/metal/moldframe.json")));
        var section = frame["attributes"]!["handbook"]!["extraSections"]!.Single();
        if ((string?)section["title"] != titleKey || (string?)section["text"] != textKey)
            throw new Exception("Frame handbook section does not reference the localized title and body");
        var files = Directory.GetFiles(Path.Combine(assets, "lang"), "*.json");
        var reference = JObject.Parse(File.ReadAllText(Path.Combine(assets, "lang/en.json")));
        var keys = reference.Properties().Select(p => p.Name).ToHashSet();
        foreach (string file in files)
        {
            var language = JObject.Parse(File.ReadAllText(file));
            if (!keys.SetEquals(language.Properties().Select(p => p.Name)))
                throw new Exception($"Localization keys differ in {file}");
            if (string.IsNullOrWhiteSpace((string?)language[titleKey])) throw new Exception($"Missing frame title in {file}");
            string body = (string?)language[textKey] ?? throw new Exception($"Missing frame body in {file}");
            // This entry uses an XML-compatible VTML subset, apart from the unclosed br tags.
            var markup = XElement.Parse("<root>" + body.Replace("<br>", "<br/>") + "</root>");
            if (markup.Descendants().Any(e => e.Name.LocalName is not ("strong" or "br" or "hk")))
                throw new Exception($"Unexpected VTML tag in {file}");
            var hotkeys = markup.Descendants("hk").Select(e => e.Value).ToArray();
            if (hotkeys.Count(k => k == "rightmouse") != 3 || hotkeys.Count(k => k == "ctrl") != 1 || hotkeys.Length != 4
                || body.Contains("{R}") || body.Contains("{C}"))
                throw new Exception($"Missing or invalid hotkey symbols in {file}");
            if (markup.Descendants("strong").Count() != 7 || !body.Contains("300") || !Regex.IsMatch(body, "1[., ]?200"))
                throw new Exception($"Missing handbook sections or metal quantities in {file}");
        }
        Console.WriteLine($"PASS: frame handbook section resolves in all {files.Length} locales with matching keys and valid VTML hotkey markup");
    }
}
