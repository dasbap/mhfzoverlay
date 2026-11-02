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
        if (id <= 0 || id >= ushort.MaxValue || !tables.Value.TryGetValue(table, out var entries)
            || !entries.TryGetValue(id, out var name) || string.IsNullOrWhiteSpace(name)
            || name is "None" or "Empty" or "Dummy" or "UNK" or "Unknown" or "?") return null;
        return name;
    }
}
