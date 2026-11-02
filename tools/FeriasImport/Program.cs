using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using RainOverlay.Core;

// Offline factual export only. No JavaScript evaluation, game access, or network execution.
if (args.Length != 2) { Console.Error.WriteLine("FeriasImport <source-cache-folder> <new-output.bin>"); return 1; }
const string commit = "b7911a0f8c87891f7196ef8c394e182f062e9d57";
var folder = Path.GetFullPath(args[0]);
var expected = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ExpectedSources.json")))!;
foreach (var file in expected)
{
    using var input = File.OpenRead(Path.Combine(folder, file.Key));
    if (Convert.ToHexString(SHA256.HashData(input)) != file.Value) throw new InvalidDataException("Source Ferias différente du commit référencé : " + file.Key);
}
var all = new Dictionary<string, ReferenceEquipment>(StringComparer.Ordinal);
var skill = Sections(File.ReadAllText(Path.Combine(folder, "ferias-skill_equip.js")), "SkillForm");
var patterns = skill["sozai"].EnumerateArray().Select(e => e.GetString()!.Split(',')).ToArray();
var defenses = skill["def"].EnumerateArray().Select(e => e.GetString()!.Split(',').Select(int.Parse).ToArray()).ToArray();
var zenny = skill["zeny"].EnumerateArray().Select(e => e.GetString()!.Split(',').Select(int.Parse).ToArray()).ToArray();
foreach (var (domain, prefix) in new[] { ("head", "h"), ("body", "b"), ("arm", "a"), ("wst", "w"), ("leg", "l") })
foreach (var row in skill[domain].EnumerateObject())
{
    var f = row.Value.GetString()!.Split(',');
    if (f.Length < 32 || row.Name == "0000" || Int(f[24]) is not int max || max is < 1 or > 7) continue;
    int? pattern = Hex(f[23]), defensePattern = Hex(f[30]), zennyPattern = Hex(f[29]);
    var materials = pattern is int p && p < patterns.Length ? patterns[p] : null;
    int? defense = Int(f[26]); long? money = Int(f[25]);
    var levels = new List<ReferenceLevel>();
    for (int level = 1; level <= max; level++)
    {
        if (level > 1 && defense.HasValue)
        {
            if (defensePattern is int dp && dp < defenses.Length)
            {
                int rate = defenses[dp][level - 1], old = defense.Value;
                bool exact = rate == 100 || (dp == 5 && rate == 102 && old == 51)
                    || ((rate * old) % 100 == 0 && !(rate == 120 && old is 25 or 45 or 50 or 90 or 100)
                        && !(rate == 108 && old == 25));
                defense = old * rate / 100 + (exact ? 0 : 1);
            }
            else defense = null;
        }
        long? cost = level == 1 ? money : money.HasValue && zennyPattern is int zp && zp < zenny.Length
            ? money.Value * zenny[zp][level - 1] / 100 : null;
        // The level-one pattern is the upgrade from the explicit parent; craft recipes are separate.
        levels.Add(new(level, defense, null, null,
            materials != null ? Materials(materials[level - 1]) : null, cost));
    }
    var parent = Regex.Match(f[20], "^([0-9A-Fa-f]{4})([1-7])$");
    all.Add(prefix + row.Name, new(prefix + row.Name, f[0], $"bougu/{domain}.htm#l{row.Name}", Int(f[3]),
        parent.Success ? new[] { new ReferenceParent(prefix + parent.Groups[1].Value.ToUpperInvariant(), int.Parse(parent.Groups[2].Value)) }
            : Array.Empty<ReferenceParent>(), levels.ToArray(), Array.Empty<string>()));
}

var damage = Sections(File.ReadAllText(Path.Combine(folder, "ferias-damage_equip.js")), "DamageForm");
var types = new[] { "taiken", "heavy", "hammer", "lance", "katate", "right", "souken", "tachi", "horn", "gunlance", "yumi", "tonfa", "slaxe", "magspike" };
var reverse = FirstObject(File.ReadAllText(Path.Combine(folder, "ferias-sozai_buki_sozai.js")), "Sozai");
var weaponRecipes = new Dictionary<(string Key, int Level, char Method), List<ReferenceMaterial>>();
var ambiguous = new HashSet<(string, int, char)>();
foreach (var material in reverse.EnumerateObject())
{
    int? item = Hex(material.Name); if (item == null) continue;
    foreach (var code in material.Value.GetString()!.Split(','))
    {
        if (code.Length < 7 || !"0123456789ABCD".Contains(code[0])) continue;
        char method = code[5];
        // Separate ordinary/G upgrades from crafting. Never merge alternative methods.
        int level = method == '4' && code.Length >= 9 && int.TryParse(code.AsSpan(6, 2), out int lv) ? lv : 1;
        if (method is not ('1' or '3' or '4')) continue;
        string quantity = code[(method == '4' ? 8 : 6)..];
        var key = (code[..5], level, method);
        if (!int.TryParse(quantity, out int count) || count <= 0) { ambiguous.Add(key); continue; }
        if (!weaponRecipes.TryGetValue(key, out var list)) weaponRecipes.Add(key, list = new());
        if (list.Any(m => m.ItemId == item.Value)) { ambiguous.Add(key); continue; }
        list.Add(new(item.Value, count));
    }
}
for (int type = 0; type < types.Length; type++)
{
    string domain = types[type], prefix = type.ToString("X");
    var parents = new Dictionary<string, List<ReferenceParent>>();
    string page = Path.Combine(folder, $"ferias-buki_{domain}.htm");
    if (File.Exists(page))
    {
        string html = File.ReadAllText(page);
        foreach (Match match in Regex.Matches(html, "<tr><td id=\"l(?<id>[0-9A-F]{4})\">(?<head>.*?)</td>", RegexOptions.Singleline))
        {
            var links = new List<ReferenceParent>();
            foreach (Match link in Regex.Matches(match.Groups["head"].Value, "<a href=\"#l(?<id>[0-9A-F]{4})\">(?<text>.*?)</a>"))
                if (WebUtility.HtmlDecode(link.Groups["text"].Value).Contains('←'))
                    links.Add(new(prefix + link.Groups["id"].Value, 1));
            parents[prefix + match.Groups["id"].Value] = links.Distinct().ToList();
        }
    }
    foreach (var row in damage[domain].EnumerateObject())
    {
        if (!Regex.IsMatch(row.Name, "^[0-9A-F]{4}$")) continue;
        string key = prefix + row.Name; var f = row.Value.GetString()!.Split(',');
        if (f.Length < 15) continue;
        var levels = new List<ReferenceLevel>();
        if (f[13] is "K" or "L" or "M" or "R")
        {
            var data = f[14].Split('!', StringSplitOptions.RemoveEmptyEntries);
            if (data.Length is < 1 or > 50) continue;
            for (int i = 0; i < data.Length; i++)
            {
                var values = data[i].Split('.'); if (values.Length < 4) { levels.Clear(); break; }
                levels.Add(new(i + 1, null, Int(values[0]), Int(values[3]) ?? (values[3].Length == 0 ? 0 : null), Recipe(key, i + 1, i == 0 ? '3' : '4'), null));
            }
        }
        else if (f[13] is not ("E" or "F" or "N" or "Q"))
            levels.Add(new(1, null, Int(f[1]), Int(f[6]) ?? (f[6].Length == 0 ? 0 : null), Recipe(key, 1, '1'), null));
        if (levels.Count == 0) continue;
        all.Add(key, new(key, f[0], $"buki/{domain}{(f[13] is "K" or "L" or "M" or "R" ? "_g" : f[13] == "A" ? "_sp" : "")}.htm#l{row.Name}", Int(f[7]),
            parents.GetValueOrDefault(key)?.ToArray() ?? Array.Empty<ReferenceParent>(), levels.ToArray(), Array.Empty<string>()));
    }
}
foreach (var key in all.Keys.ToArray())
{
    var item = all[key];
    all[key] = item with { Parents = item.Parents.Where(p => all.TryGetValue(p.Key, out var parent)
        && parent.Levels.Any(l => l.Number == p.Level)).ToArray() };
}
var children = all.Values.SelectMany(item => item.Parents.Select(p => (Parent: p.Key, Child: item.Key)))
    .GroupBy(p => p.Parent).ToDictionary(g => g.Key, g => g.Select(p => p.Child).Distinct().ToArray());
foreach (var key in all.Keys.ToArray()) all[key] = all[key] with { NextKeys = children.GetValueOrDefault(key) ?? Array.Empty<string>() };
var roots = all.Keys.ToDictionary(k => k, k => k);
string Root(string key) { while (roots[key] != key) { roots[key] = roots[roots[key]]; key = roots[key]; } return key; }
foreach (var item in all.Values) foreach (var parent in item.Parents) roots[Root(item.Key)] = Root(parent.Key);
var groups = all.Values.GroupBy(e => Root(e.Key)).Select(g => g.OrderBy(e => e.Key).ToArray()).ToArray();
var blocks = groups.Select(g => Zip(g)).ToArray(); long offset = 0;
var descriptions = blocks.Select(b => { var d = new ReferenceBlock(offset, b.Length); offset += b.Length; return d; }).ToArray();
var index = new ReferenceIndex(commit, FeriasReferenceCatalog.SourceUrl,
    groups.SelectMany((g, i) => g.Select(e => (e.Key, Group: i))).ToDictionary(e => e.Key, e => e.Group), descriptions);
using (var output = new BinaryWriter(new FileStream(args[1], FileMode.CreateNew, FileAccess.Write)))
{
    output.Write(Encoding.ASCII.GetBytes("RFRC0001")); var bytes = Zip(index); output.Write(bytes.Length); output.Write(bytes);
    foreach (var block in blocks) output.Write(block);
}
Console.WriteLine($"{all.Count} reference items, {groups.Length} indexed families, {new FileInfo(args[1]).Length:N0} bytes. Unknown recipes remain null.");
Console.WriteLine($"Largest family: {groups.Max(g => g.Length)} entries; {groups.Max(g => g.Sum(e => e.Levels.Length))} level records.");
return 0;

ReferenceMaterial[]? Recipe(string key, int level, char method) => !ambiguous.Contains((key, level, method))
    && weaponRecipes.TryGetValue((key, level, method), out var items) ? items.OrderBy(m => m.ItemId).ToArray() : null;
static int? Int(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : null;
static int? Hex(string text) => int.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value) ? value : null;
static ReferenceMaterial[]? Materials(string text)
{
    var result = new List<ReferenceMaterial>();
    foreach (var token in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
    {
        var match = Regex.Match(token, "^([0-9A-Fa-f]{4})([1-9][0-9]*)(?:R)?$");
        if (!match.Success || Hex(match.Groups[1].Value) is not int id || Int(match.Groups[2].Value) is not int count) return null;
        result.Add(new(id, count));
    }
    return result.Count > 0 ? result.ToArray() : null;
}
static byte[] Zip<T>(T value)
{
    using var bytes = new MemoryStream();
    using (var gzip = new GZipStream(bytes, CompressionLevel.SmallestSize, true)) JsonSerializer.Serialize(gzip, value);
    return bytes.ToArray();
}
static Dictionary<string, JsonElement> Sections(string text, string owner)
{
    var result = new Dictionary<string, JsonElement>();
    foreach (Match match in Regex.Matches(text, owner + "\\.setEquip\\(\"(?<name>[^\"]+)\"\\s*,\\s*(?<body>[{\\[])") )
        result.Add(match.Groups["name"].Value, Json(text, match.Groups["body"].Index));
    return result;
}
static JsonElement FirstObject(string text, string name)
{
    var match = Regex.Match(text, "\\b" + name + "\\s*:\\s*(?<body>\\{)");
    if (!match.Success) throw new InvalidDataException("Missing data section: " + name);
    return Json(text, match.Groups["body"].Index);
}
static JsonElement Json(string text, int start)
{
    int depth = 0; bool quoted = false, escape = false;
    for (int end = start; end < text.Length; end++)
    {
        char c = text[end];
        if (quoted) { if (escape) escape = false; else if (c == '\\') escape = true; else if (c == '"') quoted = false; }
        else if (c == '"') quoted = true;
        else if (c is '{' or '[') depth++;
        else if (c is '}' or ']' && --depth == 0)
        {
            using var document = JsonDocument.Parse(text.Substring(start, end - start + 1));
            return document.RootElement.Clone();
        }
    }
    throw new InvalidDataException("Unterminated JSON data section.");
}
