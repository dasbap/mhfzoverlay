namespace RainOverlay.Core;

public sealed record FloatingDamage(long Entity, int MonsterId, long Amount, long CreatedAt);

/// <summary>Publishes observed per-monster losses once; no guessed hit position or player.</summary>
public sealed class FloatingDamageFeed
{
    public const int Lifetime = 800;
    public const int MaximumVisible = 3;
    public const int MergeWindow = 120;
    private readonly Dictionary<(int Slot, long Entity, int Id), long> previous = new();
    private readonly List<FloatingDamage> active = new();
    private long? lastRead;
    private long? total;

    public IReadOnlyList<FloatingDamage> Visible(long now)
    {
        active.RemoveAll(p => now < p.CreatedAt || now - p.CreatedAt >= Lifetime);
        return active.ToArray();
    }

    public void Observe(OverlaySnapshot snapshot, long now, bool enabled)
    {
        if (!enabled || snapshot.ObservedLoss is null or < 0 || snapshot.Monsters.Length == 0)
        { Clear(); return; }
        if (lastRead.HasValue && (now < lastRead || now - lastRead > 250) || snapshot.ObservedLoss < total) Clear();
        lastRead = now; total = snapshot.ObservedLoss;
        Visible(now);
        var present = snapshot.Monsters.Select(m => (m.Slot, m.Entity, m.Id)).ToHashSet();
        foreach (var key in previous.Keys.Where(k => !present.Contains(k)).ToArray())
        {
            previous.Remove(key);
            active.RemoveAll(p => p.Entity == key.Entity && p.MonsterId == key.Id);
        }
        foreach (var monster in snapshot.Monsters)
        {
            var key = (monster.Slot, monster.Entity, monster.Id);
            if (monster.ObservedLoss < 0)
            {
                previous.Remove(key);
                active.RemoveAll(p => p.Entity == monster.Entity && p.MonsterId == monster.Id);
                continue;
            }
            bool known = previous.TryGetValue(key, out long before);
            previous[key] = monster.ObservedLoss;
            if (!known) continue; // Never replay damage from before attachment/re-enabling.
            if (monster.ObservedLoss < before)
            { active.RemoveAll(p => p.Entity == monster.Entity && p.MonsterId == monster.Id); continue; }
            long delta = monster.ObservedLoss - before;
            if (delta <= 0) continue;
            int recent = active.FindLastIndex(p => p.Entity == monster.Entity && p.MonsterId == monster.Id
                && now - p.CreatedAt <= MergeWindow);
            if (recent >= 0) active[recent] = active[recent] with { Amount = checked(active[recent].Amount + delta) };
            else active.Add(new(monster.Entity, monster.Id, delta, now));
            while (active.Count > MaximumVisible) active.RemoveAt(0);
        }
    }
    public void Clear() { previous.Clear(); active.Clear(); lastRead = null; total = null; }
}
