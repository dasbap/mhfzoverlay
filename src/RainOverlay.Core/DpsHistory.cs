namespace RainOverlay.Core;

public sealed record DpsPoint(long Milliseconds, double Total, double?[] Players)
{
    public double? TeamEffect { get; init; }
    public double? Unassigned { get; init; }
}

/// <summary>Bounded display history. Missing data clears the curve, never adds zero samples.</summary>
public sealed class DpsHistory
{
    public const int Duration = 60_000;
    public const int Resolution = 250;
    private readonly List<DpsPoint> points = new();
    private long? previousTotal;
    public IReadOnlyList<DpsPoint> Points => points;
    public void Observe(OverlaySnapshot snapshot, long now)
    {
        if (snapshot.ObservedDps is not double total || !double.IsFinite(total) || total < 0 || snapshot.ObservedLoss == null || snapshot.Monsters.Length == 0) return;
        if (snapshot.ObservedLoss < previousTotal || points.Count > 0 && now < points[^1].Milliseconds) Clear();
        previousTotal = snapshot.ObservedLoss;
        points.RemoveAll(p => p.Milliseconds < now - Duration);
        if (points.Count > 0 && now - points[^1].Milliseconds < Resolution) return;
        var players = new double?[4];
        foreach (var member in snapshot.Party)
            if (member.Slot is >= 0 and < 4 && member.EstimatedDps is double rate
                && double.IsFinite(rate) && rate >= 0)
                players[member.Slot] = rate;
        // No authoritative player amount is currently available. Legacy candidates stay hidden.
        points.Add(new(now, total, players)
        {
            TeamEffect = snapshot.TeamEffect is > 0 && snapshot.TeamEffectDps is >= 0
                && double.IsFinite(snapshot.TeamEffectDps.Value) ? snapshot.TeamEffectDps : null,
            Unassigned = snapshot.Unassigned is >= 0 && snapshot.UnassignedDps is >= 0
                && double.IsFinite(snapshot.UnassignedDps.Value) ? snapshot.UnassignedDps : null
        });
    }
    public void Clear() { points.Clear(); previousTotal = null; }
}
