using System.IO.Compression;
using System.Text.Json;

namespace RainOverlay.Core;

public static class GearCatalog
{
    private static readonly Lazy<Dictionary<string, Dictionary<int, string>>> tables = new(() =>
    {
        using var resource = typeof(GearCatalog).Assembly.GetManifestResourceStream("RainOverlay.LegacyGear.json.gz")!;
        using var gzip = new GZipStream(resource, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<int, string>>>(gzip)!;
    });
    public static string? Find(string table, int id)
    {
        // EZlion stops at 125 and labels that entry as a generic placeholder.
        // Complete the documented area-effect IDs without changing the legacy resource.
        // Provenance and Rain validation limits: docs/sigil-area-effects.fr.md.
        if (table == "SkillSigil" && id is >= 125 and <= 131)
            return id switch
            {
                125 => "AoE Attack",
                126 => "AoE Element",
                127 => "AoE Affinity",
                128 => "AoE Status",
                129 => "AoE Stun",
                130 => "AoE Healing",
                131 => "AoE All Resistance",
                _ => null
            };
        if (id <= 0 || id >= ushort.MaxValue || !tables.Value.TryGetValue(table, out var entries)
            || !entries.TryGetValue(id, out var name) || string.IsNullOrWhiteSpace(name)
            || name is "None" or "Empty" or "Dummy" or "UNK" or "Unknown" or "?") return null;
        return name;
    }
}
