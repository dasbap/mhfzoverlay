using System.Text.Json;

namespace RainOverlay.Core;

/// <summary>Original EZlion 8.0.0 order, zero-based indices. No anatomical guesses.</summary>
public static class MonsterPartNameCatalog
{
    private sealed record Group(int[] Species, string[] Names);
    private static readonly Group[] groups = Load();
    private static Group[] Load()
    {
        using var stream = typeof(MonsterPartNameCatalog).Assembly.GetManifestResourceStream("RainOverlay.LegacyMonsterParts.json")!;
        return JsonSerializer.Deserialize<Group[]>(stream)!;
    }
    public static string? Find(int species, int index)
    {
        if (species is <= 0 or > 255 || index is < 0 or > 9) return null;
        var group = groups.FirstOrDefault(g => g.Species.Contains(species));
        if (group == null || index >= group.Names.Length) return null;
        var name = group.Names[index];
        return string.IsNullOrWhiteSpace(name) || name is "None" or "?" ? null : name;
    }
    public static string? French(int species, int index) => Find(species, index) switch
    {
        "Body" => "Corps", "L. Fin" => "Nageoire G", "R. Fin" => "Nageoire D",
        "L. Leg" => "Patte G", "R. Leg" => "Patte D", "Neck" => "Cou",
        "Head" => "Tête", "Tail" => "Queue", "Tail Tip" => "Bout de queue",
        var name => name
    };
}
