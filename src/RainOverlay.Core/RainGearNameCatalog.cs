using System.IO.Compression;
using System.Text.Json;

namespace RainOverlay.Core;

public static class RainGearNameCatalog
{
    private sealed record Entry(string j, string f, string e);

    private static readonly Lazy<Dictionary<string, Entry>> Entries = new(Load);

    public static string? Find(string slot, int id)
    {
        if (id <= 0 || id > ushort.MaxValue) return null;
        string? prefix = slot.ToLowerInvariant() switch
        {
            "head" or "tete" or "t�te" => "h",
            "body" or "torse" => "b",
            "arms" or "bras" => "a",
            "waist" or "taille" => "w",
            "legs" or "jambes" => "l",
            _ => null
        };
        if (prefix == null) return null;
        string key = prefix + id.ToString("X4");
        if (!Entries.Value.TryGetValue(key, out var entry)) return null;
        string? french = Useful(entry.f);
        if (french != null) return french;
        string? ferias = Useful(FeriasReferenceCatalog.Shared.Value.Find(key)?.Name);
        if (ferias != null) return ferias;
        string? english = Useful(entry.e);
        if (english != null) return english;
        return string.IsNullOrWhiteSpace(entry.j) ? null : entry.j.Trim();
    }

    private static Dictionary<string, Entry> Load()
    {
        using var resource = typeof(RainGearNameCatalog).Assembly
            .GetManifestResourceStream("RainOverlay.RainGearNames.json.gz")
            ?? throw new InvalidDataException("Catalogue d'armures Rain absent.");
        using var gzip = new GZipStream(resource, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<Dictionary<string, Entry>>(gzip)
            ?? throw new InvalidDataException("Catalogue d'armures Rain invalide.");
    }

    private static string? Useful(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        string name = value.Trim();
        if (name is "?" or "Unknown" or "UNK" or "Dummy" or "Empty") return null;
        return name.Any(IsJapanese) ? null : name;
    }

    private static bool IsJapanese(char value)
        => value is >= '\u3040' and <= '\u30FF'
            or >= '\u3400' and <= '\u9FFF'
            or >= '\uF900' and <= '\uFAFF';
}
