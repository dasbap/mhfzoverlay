using System.Collections;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;

// Offline catalog export only. Loads the original static name tables, never a game process.
if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: RainCatalogExport <EZlion.dll> <new-output.json.gz>");
    return 1;
}
var assembly = Assembly.LoadFrom(args[0]);
var result = new Dictionary<string, Dictionary<int, string>>();
foreach (var name in new[] { "WeaponBlademaster", "WeaponGunner", "ArmorHead", "ArmorChest",
    "ArmorArms", "ArmorWaist", "ArmorLegs", "Item", "SkillSigil", "SkillArmor", "SkillZenith" })
{
    var type = assembly.GetType("EZlion.Mapper." + name, true)!;
    var table = (IDictionary)type.GetProperty("IDName")!.GetValue(null)!;
    var entries = new Dictionary<int, string>();
    foreach (DictionaryEntry entry in table)
        entries.Add(Convert.ToInt32(entry.Key), entry.Value?.ToString() ?? "");
    result.Add(name, entries);
    Console.WriteLine($"{name}: {entries.Count}");
}
using var output = new FileStream(args[1], FileMode.CreateNew, FileAccess.Write);
using var gzip = new GZipStream(output, CompressionLevel.SmallestSize);
JsonSerializer.Serialize(gzip, result);
return 0;
