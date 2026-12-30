namespace RainOverlay.Core;

/// <summary>Keep empty and diagnostic panels out of the combat view.</summary>
public static class CombatHudPolicy
{
    public static bool HasDamage(OverlaySnapshot snapshot)
        => snapshot.Monsters.Length > 0 && snapshot.ObservedLoss is > 0;

    public static double? ValidDps(double? value)
        => value is double dps && double.IsFinite(dps) && dps >= 0 ? dps : null;

    public static bool ShowGraph(OverlaySnapshot snapshot, bool enabled)
        => enabled && HasDamage(snapshot) && ValidDps(snapshot.ObservedDps).HasValue;

    public static PartyReading[] PartyRows(OverlaySnapshot snapshot, bool showParty, bool showDamage, bool compact)
    {
        if (!showParty) return Array.Empty<PartyReading>();
        var valid = snapshot.Party.Where(p => p.Slot is >= 0 and < 4);
        if (!compact) return showDamage ? valid.ToArray() : valid.Select(p => p with { AttributedLoss = null, EstimatedDps = null }).ToArray();
        return Array.Empty<PartyReading>();
    }
}
