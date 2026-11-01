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
        "Arms" => "Bras", "Back" => "Dos", "Belly" => "Ventre", "Chest" => "Poitrine",
        "Claws" => "Griffes", "Crystal" => "Cristal", "Face" => "Face", "Feeler" => "Palpe",
        "Forelegs" => "Pattes avant", "Hindlegs" => "Pattes arr.",
        "Horn" => "Corne", "Horns" => "Cornes", "Legs" => "Pattes",
        "L. Arm" => "Bras G", "R. Arm" => "Bras D",
        "L. Claw" => "Griffe G", "R. Claw" => "Griffe D",
        "L. Foreleg" => "Patte av. G", "R. Foreleg" => "Patte av. D",
        "L. Hindleg" => "Patte arr. G", "R. Hindleg" => "Patte arr. D",
        "L. Legs" => "Pattes G", "R. Legs" => "Pattes D",
        "L. Limbs" => "Membres G", "R. Limbs" => "Membres D",
        "L. Wing" => "Aile G", "R. Wing" => "Aile D",
        "L.Forewing" => "Aile av. G", "R.Forewing" => "Aile av. D",
        "L.Wingclaw" => "Griffe aile G", "R.Wingclaw" => "Griffe aile D",
        "Shell" => "Carapace", "Skull" => "Crâne", "Sub Tails" => "Queues sec.",
        "Tail/Back" => "Queue/dos", "Tail/Leg" => "Queue/patte", "Throat" => "Gorge",
        "Torso" => "Tronc", "Wings" => "Ailes",
        var name => name
    };
}
