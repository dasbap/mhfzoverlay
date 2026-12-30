namespace RainOverlay.Core;

public sealed record ElementalDefenseRow(int Slot, string Name, string Kind, float? Fire, float? Water, float? Thunder, float? Ice, float? Dragon);

public static class ElementalDefenseTable
{
    public static ElementalDefenseRow[] From(OverlaySnapshot snapshot)
        => snapshot.Party.Where(p => p.Slot is >= 0 and < 4).OrderBy(p => p.Slot).Select(p =>
        {
            var values = p.Resistances is { Length: 5 } && p.Resistances.All(v => float.IsFinite(v) && v is >= -1000 and <= 1000) ? p.Resistances : null;
            return new ElementalDefenseRow(p.Slot, p.Name.EndsWith("(nom indisponible)", StringComparison.Ordinal) ? $"Emplacement {p.Slot + 1}" : p.Name, p.Human ? "Joueur" : "Compagnon", values?[0], values?[1], values?[2], values?[3], values?[4]);
        }).ToArray();
}
