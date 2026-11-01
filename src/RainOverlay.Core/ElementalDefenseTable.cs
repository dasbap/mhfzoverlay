namespace RainOverlay.Core;

public sealed record ElementalDefenseRow(int Slot, string Name, string Kind,
    float Fire, float Water, float Thunder, float Ice, float Dragon);

/// <summary>Menu-only projection of already validated party data. Never substitutes missing values.</summary>
public static class ElementalDefenseTable
{
    public static ElementalDefenseRow[] From(OverlaySnapshot snapshot)
        => snapshot.Party.Where(p => p.Slot is >= 0 and < 4 && p.Resistances is { Length: 5 }
                && p.Resistances.All(v => float.IsFinite(v) && v is >= -1000 and <= 1000))
            .OrderBy(p => p.Slot)
            .Select(p => new ElementalDefenseRow(p.Slot,
                p.Name.EndsWith("(nom indisponible)", StringComparison.Ordinal) ? $"Emplacement {p.Slot + 1}" : p.Name,
                p.Human ? "Joueur" : "Compagnon", p.Resistances![0], p.Resistances[1], p.Resistances[2],
                p.Resistances[3], p.Resistances[4])).ToArray();
}
