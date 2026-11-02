namespace RainOverlay.Core;

public sealed record EquipmentStage(string Key, int Level);
public enum UpgradePlanStatus { Unchanged, Upgrade, ComparisonOnly, Unavailable, Ambiguous }
public sealed record UpgradePlanResult(UpgradePlanStatus Status, ReferenceLevel[] Steps,
    ReferenceMaterial[]? Materials, long? Zenny);
public sealed record MaterialTotal(int ItemId, long Quantity);

/// <summary>Reference paths only. No refunds, guessed recipes, or changes to observed equipment.</summary>
public static class UpgradePlan
{
    public static UpgradePlanResult Resolve(ReferenceEquipment[] family, EquipmentStage from, EquipmentStage target)
    {
        var items = family.ToDictionary(e => e.Key, StringComparer.Ordinal);
        bool Valid(EquipmentStage stage) => items.TryGetValue(stage.Key, out var item) && item.Levels.Any(l => l.Number == stage.Level);
        if (!Valid(from) || !Valid(target)) return Result(UpgradePlanStatus.Unavailable);
        if (from == target) return Result(UpgradePlanStatus.Unchanged);
        var queue = new Queue<EquipmentStage>(); queue.Enqueue(from);
        var distances = new Dictionary<EquipmentStage, int> { [from] = 0 };
        var ways = new Dictionary<EquipmentStage, int> { [from] = 1 };
        var previous = new Dictionary<EquipmentStage, EquipmentStage>();
        while (queue.TryDequeue(out var stage))
        {
            var item = items[stage.Key];
            var next = new List<EquipmentStage>();
            if (item.Levels.Any(l => l.Number == stage.Level + 1)) next.Add(new(stage.Key, stage.Level + 1));
            foreach (var key in item.NextKeys)
                if (items.TryGetValue(key, out var child) && child.Parents.Any(p => p.Key == stage.Key && stage.Level >= p.Level)
                    && child.Levels.Any(l => l.Number == 1)) next.Add(new(key, 1));
            foreach (var candidate in next.Distinct())
            {
                int distance = distances[stage] + 1;
                if (!distances.TryGetValue(candidate, out int known))
                {
                    distances[candidate] = distance; ways[candidate] = ways[stage]; previous[candidate] = stage; queue.Enqueue(candidate);
                }
                else if (known == distance) ways[candidate] = Math.Min(2, ways[candidate] + ways[stage]);
            }
            if (distances.Count > 30_000) return Result(UpgradePlanStatus.Unavailable);
        }
        if (!distances.ContainsKey(target)) return Result(UpgradePlanStatus.ComparisonOnly);
        if (ways[target] != 1) return Result(UpgradePlanStatus.Ambiguous);
        var path = new List<ReferenceLevel>();
        for (var stage = target; stage != from; stage = previous[stage])
            path.Add(items[stage.Key].Levels.Single(l => l.Number == stage.Level));
        path.Reverse();
        ReferenceMaterial[]? materials = null;
        long? money = null;
        if (path.All(l => l.Materials != null))
        {
            try
            {
                materials = path.SelectMany(l => l.Materials!).GroupBy(m => m.ItemId)
                    .Select(g => new ReferenceMaterial(g.Key, checked(g.Sum(m => m.Quantity)))).OrderBy(m => m.ItemId).ToArray();
            }
            catch (OverflowException) { return Result(UpgradePlanStatus.Unavailable); }
        }
        if (path.All(l => l.Zenny.HasValue)) money = path.Sum(l => l.Zenny!.Value);
        return new(UpgradePlanStatus.Upgrade, path.ToArray(), materials, money);
    }

    public static MaterialTotal[]? Total(IEnumerable<UpgradePlanResult> plans)
    {
        var selected = plans.Where(p => p.Status != UpgradePlanStatus.Unchanged).ToArray();
        // Never silently omit a missing recipe or a comparison-only selection from the shopping list.
        if (selected.Length == 0 || selected.Any(p => p.Status != UpgradePlanStatus.Upgrade || p.Materials == null)) return null;
        return selected.SelectMany(p => p.Materials!).GroupBy(m => m.ItemId)
            .Select(g => new MaterialTotal(g.Key, g.Sum(m => (long)m.Quantity))).OrderBy(m => m.ItemId).ToArray();
    }
    private static UpgradePlanResult Result(UpgradePlanStatus status) => new(status, Array.Empty<ReferenceLevel>(), null, null);
}
