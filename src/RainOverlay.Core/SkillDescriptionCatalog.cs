using System.Text.Json;

namespace RainOverlay.Core;

public static class SkillDescriptionCatalog
{
    private sealed record Catalog(Dictionary<string, string> Armor, Dictionary<string, string> Zenith);
    private static readonly Lazy<Catalog> Data = new(Load);

    private static Catalog Load()
    {
        using var stream = typeof(SkillDescriptionCatalog).Assembly.GetManifestResourceStream("RainOverlay.SkillDescriptions.json")!;
        var catalog = JsonSerializer.Deserialize<Catalog>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        return new(NormalizeEntries(catalog.Armor), NormalizeEntries(catalog.Zenith));
    }

    private static Dictionary<string, string> NormalizeEntries(Dictionary<string, string> entries)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in entries) result.TryAdd(Normalize(pair.Key), pair.Value);
        return result;
    }
    public static string? Find(string name, bool zenith = false)
    {
        var entries = zenith ? Data.Value.Zenith : Data.Value.Armor;
        return entries.TryGetValue(Normalize(name), out var description) ? description : null;
    }

    private static string Normalize(string value)
        => string.Concat(value.Where(char.IsLetterOrDigit)).ToLowerInvariant();
}