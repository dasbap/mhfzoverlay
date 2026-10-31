using MHFZ_Overlay.Services.Memory;

namespace RainOverlay.Core;

public sealed record MonsterReading(int Slot, int Id, long Entity, int Health,
    int? Maximum, long ObservedLoss, int? LastLoss)
{
    public double? Percent => Maximum is > 0 && Health <= Maximum ? 100.0 * Health / Maximum : null;
}
public sealed record PartyReading(int Slot, string Name, bool Human, float[]? Resistances,
    long? AttributedLoss, double? EstimatedDps);
public sealed record OverlaySnapshot(string Status, MonsterReading[] Monsters, PartyReading[] Party,
    long? ObservedLoss = null, double? ObservedDps = null, long? Unassigned = null)
{
    public static OverlaySnapshot Empty(string status) => new(status, Array.Empty<MonsterReading>(), Array.Empty<PartyReading>());
}

/// <summary>Pure data collector; supplied memory may be entirely simulated.</summary>
public sealed class Telemetry
{
    private readonly Func<long, int, byte[]?> read;
    private readonly long engine;
    private readonly Func<Func<long, int, byte[]?>, long, bool> validate;
    private readonly ObservedHealthDamageTracker tracker = new();
    private readonly Dictionary<int, (long Entity, int Id, int Health, long Total)> previous = new();
    private readonly Dictionary<int, (int Amount, long At)> lastLoss = new();
    private string? rosterKey;
    private readonly StableHealthSample[] stable = Enumerable.Range(0, 4).Select(_ => new StableHealthSample()).ToArray();
    private (int Quest, int Area, int Road, int Floor)? context;

    public Telemetry(Func<long, int, byte[]?> read, long engine)
        : this(read, engine, MemoryModuleResolver.IsKnownHgeEngine) { }

    internal Telemetry(Func<long, int, byte[]?> read, long engine,
        Func<Func<long, int, byte[]?>, long, bool> validate)
    {
        this.read = (a, n) => MemoryReadGuard.Read(read, a, n);
        this.engine = engine;
        this.validate = validate;
    }

    private int? U16(long offset)
    {
        var b = read(engine + offset, 2);
        return b == null ? null : BitConverter.ToUInt16(b, 0);
    }
    private int? U8(long offset) => read(engine + offset, 1)?[0];
    private (int Quest, int Area, int Road, int Floor)? Context()
    {
        var quest = U16(0xEBEE53C); var area = U16(0xDC6BF48); var road = U8(0xDCD4490);
        var floor = road > 0 ? U16(0xE87FAF0) : 0;
        return quest.HasValue && area.HasValue && road.HasValue && floor.HasValue
            ? (quest.Value, area.Value, road.Value, floor.Value) : null;
    }
    private OverlaySnapshot Clear(string status)
    {
        context = null; rosterKey = null; tracker.Reset(); previous.Clear(); lastLoss.Clear();
        foreach (var health in stable) health.Reset();
        return OverlaySnapshot.Empty(status);
    }
    public OverlaySnapshot Poll(long milliseconds)
    {
        // Signature/header reads only until validation succeeds. Revalidated every poll.
        if (!validate(read, engine)) return Clear("Moteur inconnu ou signatures modifiées : lecture arrêtée.");
        var before = Context();
        if (before == null || before.Value.Quest == 0) return Clear("Chargement ou hors quête — données indisponibles.");
        if (context != before) Clear("Changement de zone");
        context = before;
        long root = before.Value.Road > 0 ? 0xE37DF18 : 0xE37DD38;
        var members = Enumerable.Range(0, 4).Select(i => RainPartyReader.Read(read, engine, i)).ToArray();
        string currentRoster = string.Join("|", members.Select(m => m == null ? "absent" : $"{m.NativeActor}:{m.Name}:{m.Human}"));
        if (rosterKey != null && rosterKey != currentRoster)
        {
            Clear("Groupe modifié"); context = before;
        }
        rosterKey = currentRoster;
        var monsters = new List<MonsterReading>();
        for (int slot = 0; slot < 4; slot++)
        {
            int id = RainLoadedMonsterReader.ReadId(read, engine, root, slot);
            var sample = id == 0 ? null : RainHealthDamageReader.Read(read, engine, root, slot);
            if (sample == null || RainLoadedMonsterReader.ReadId(read, engine, root, slot) != id)
            {
                // A gap invalidates the baseline; never bridge unreadable frames.
                if (previous.Remove(slot)) tracker.NewEncounter();
                lastLoss.Remove(slot);
                stable[slot].Reset();
                continue;
            }
            bool same = previous.TryGetValue(slot, out var prev) && prev.Entity == sample.Entity && prev.Id == id;
            if (!same) { stable[slot].Reset(); lastLoss.Remove(slot); tracker.NewEncounter(); }
            var health = stable[slot];
            health.Observe(sample.Health, milliseconds);
            int? loss = same && health.HasConfirmedValue && prev.Health > health.Value ? prev.Health - health.Value : null;
            long total = (same ? prev.Total : 0) + (loss ?? 0);
            if (loss.HasValue) lastLoss[slot] = (loss.Value, milliseconds);
            int? visibleLoss = lastLoss.TryGetValue(slot, out var last) && milliseconds - last.At < 1000 ? last.Amount : null;
            // Keep native slots, no guessed local-player identity. Missing actor => unassigned.
            int? actor = sample.Actor is int a && members[a] != null ? a : null;
            tracker.Observe(sample.Entity, id, sample.Health, actor, sample.Counters, milliseconds,
                requireContributionEvidence: true);
            previous[slot] = (sample.Entity, id, health.HasConfirmedValue ? health.Value : sample.Health, total);
            if (health.HasConfirmedValue)
                monsters.Add(new(slot, id, sample.Entity, health.Value, null, total, visibleLoss));
        }
        if (Context() != before) return Clear("Transition détectée — données invalidées.");
        // No validated max HP/status/projection reader: never derive max from first observed HP.
        var rates = tracker.RecentDps(milliseconds);
        var party = members.Select((m, i) => m == null ? null : new PartyReading(i, m.Name, m.Human,
            m.Resistances, tracker.Damage[i] > 0 ? tracker.Damage[i] : null,
            tracker.Damage[i] > 0 ? rates[i] : null)).OfType<PartyReading>().ToArray();
        return new("Lecture seule · historique partiel · attribution prudente", monsters.ToArray(), party,
            monsters.Count > 0 ? tracker.OverallDamage : null,
            monsters.Count > 0 ? rates.Sum() : null,
            monsters.Count > 0 ? tracker.UnassignedDamage + tracker.TeamEffectDamage : null);
    }
}
