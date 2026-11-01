namespace RainOverlay.Core;

public sealed record MonsterPartReading(int Index, string Name, int Current);

public static class MonsterPartHealth
{
    // Use the original per-species names accepted by the user; unknown layouts stay hidden.
    public static bool Supported(int species)
        => Enumerable.Range(0, 10).Any(index => MonsterPartNameCatalog.Find(species, index) != null);

    public static MonsterPartReading[] From(MonsterPartHealthReader.Sample? sample, int species, long entity)
    {
        if (sample == null || !sample.MonsterHealth.HasValue || !Supported(species) || sample.Species != species || sample.Entity != entity
            || sample.RawWords.Length != 10) return Array.Empty<MonsterPartReading>();
        return sample.RawWords.Select((value, index) => new { value, index, name = MonsterPartNameCatalog.French(species, index) })
            .Where(p => p.name != null && p.value != ushort.MaxValue)
            .Select(p => new MonsterPartReading(p.index, p.name!, p.value)).ToArray();
    }
}
