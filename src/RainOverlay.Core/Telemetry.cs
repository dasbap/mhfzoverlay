using MHFZ_Overlay.Services.Memory;

namespace RainOverlay.Core;

public sealed record MonsterReading(int Slot, int Id, long Entity, int Health,
    int? Maximum, long ObservedLoss, int? LastLoss)
{
    public double? Percent => Maximum is > 0 && Health <= Maximum ? 100.0 * Health / Maximum : null;
    public MonsterPartReading[] Parts { get; init; } = Array.Empty<MonsterPartReading>();
}
public sealed record PartyReading(int Slot, string Name, bool Human, float[]? Resistances,
    long? AttributedLoss, double? EstimatedDps);
public sealed record OverlaySnapshot(string Status, MonsterReading[] Monsters, PartyReading[] Party,
    long? ObservedLoss = null, double? ObservedDps = null, long? Unassigned = null,
    long? TeamEffect = null, double? TeamEffectDps = null, double? UnassignedDps = null)
{
    public EquipmentReading? Equipment { get; init; }
    public static OverlaySnapshot Empty(string status) => new(status, Array.Empty<MonsterReading>(), Array.Empty<PartyReading>());
}

/// <summary>Pure data collector; supplied memory may be entirely simulated.</summary>
public sealed class Telemetry
{
    private readonly Func<long, int, byte[]?> read;
    private readonly long engine;
    private readonly Func<Func<long, int, byte[]?>, long, bool> validate;
    private readonly ObservedHealthDamageTracker tracker = new();
    private readonly ObservedIceAgeDamage[] iceAge = Enumerable.Range(0, 4).Select(_ => new ObservedIceAgeDamage()).ToArray();
    private readonly ObservedTonfaBlast[] tonfa = Enumerable.Range(0, 4).Select(_ => new ObservedTonfaBlast()).ToArray();
    private readonly Dictionary<int, (long Entity, int Id, int Health, long Total)> previous = new();
    private readonly Dictionary<int, (int Amount, long At)> lastLoss = new();
    private readonly string?[] knownRoster = new string?[4];
    private bool rosterGap;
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
        context = null; Array.Clear(knownRoster); rosterGap = false; tracker.Reset(); ResetBaselines();
        return OverlaySnapshot.Empty(status);
    }
    private void ResetBaselines()
    {
        tracker.NewEncounter(); previous.Clear(); lastLoss.Clear();
        foreach (var health in stable) health.Reset();
        foreach (var effect in iceAge) effect.Reset();
        foreach (var effect in tonfa) effect.Reset();
    }
    private void InvalidateMonster(int slot)
    {
        if (previous.Remove(slot, out var old)) tracker.ForgetEncounter(old.Entity, old.Id);
        lastLoss.Remove(slot); stable[slot].Reset(); iceAge[slot].Reset(); tonfa[slot].Reset();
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
        var identities = members.Select(m => m == null ? null : $"{m.NativeActor}:{m.Name}:{m.Human}").ToArray();
        // An unreadable member is not proof that somebody left or was replaced.
        // Keep confirmed history, but never reuse that member for current display/attribution.
        bool changed = knownRoster.Any(identity => identity != null)
            && identities.Where((identity, i) => identity != null && identity != knownRoster[i]).Any();
        if (changed)
        {
            Clear("Groupe modifié"); context = before;
        }
        bool missing = identities.Where((identity, i) => identity == null && knownRoster[i] != null).Any();
        if (missing != rosterGap) ResetBaselines();
        rosterGap = missing;
        for (int i = 0; i < identities.Length; i++)
            if (identities[i] != null) knownRoster[i] = identities[i];
        int? local = RainLocalActorReader.Read(read, engine);
        bool requireContribution = RainAttributionPolicy.NeedsFreshCounters(members, local, rosterGap);
        var monsters = new List<MonsterReading>();
        for (int slot = 0; slot < 4; slot++)
        {
            int id = RainLoadedMonsterReader.ReadId(read, engine, root, slot);
            var sample = id == 0 ? null : RainHealthDamageReader.Read(read, engine, root, slot);
            if (sample == null || RainLoadedMonsterReader.ReadId(read, engine, root, slot) != id)
            {
                // A gap invalidates the baseline; never bridge unreadable frames.
                InvalidateMonster(slot);
                continue;
            }
            bool same = previous.TryGetValue(slot, out var prev) && prev.Entity == sample.Entity && prev.Id == id;
            if (!same) InvalidateMonster(slot);
            var deferredSample = RainIceAgeDamageReader.Read(read, engine, sample.Entity);
            var tonfaSample = RainTonfaBlastReader.Read(read, engine, sample.Entity);
            if (HgeMonsterHealthReader.Read(read, engine, root, slot) != sample.Health
                || RainLoadedMonsterReader.ReadId(read, engine, root, slot) != id)
            {
                InvalidateMonster(slot);
                continue;
            }
            var deferred = iceAge[slot].Observe(sample.Entity, sample.Health, deferredSample, milliseconds);
            var blast = tonfa[slot].Observe(sample.Entity, sample.Health, tonfaSample, milliseconds);
            var health = stable[slot];
            health.Observe(sample.Health, milliseconds);
            int? loss = same && health.HasConfirmedValue && prev.Health > health.Value ? prev.Health - health.Value : null;
            long total = (same ? prev.Total : 0) + (loss ?? 0);
            if (loss.HasValue) lastLoss[slot] = (loss.Value, milliseconds);
            int? visibleLoss = lastLoss.TryGetValue(slot, out var last) && milliseconds - last.At < 1000 ? last.Amount : null;
            // Keep native slots, no guessed local-player identity. Missing actor => unassigned.
            int? source = deferred.Consumed ? deferred.NativeActor : sample.Actor;
            int? actor = source is int a && a is >= 0 and < 4 && members[a] != null ? a : null;
            tracker.Observe(sample.Entity, id, sample.Health, actor, sample.Counters, milliseconds,
                requireContributionEvidence: requireContribution,
                confirmedDeferredSource: deferred.NativeActor.HasValue && actor.HasValue,
                confirmedTeamEffect: deferred.IsPeriodicDamage || blast.Confirmed,
                confirmedTeamEffectAt: blast.Confirmed ? blast.DamageMilliseconds : deferred.DamageMilliseconds);
            previous[slot] = (sample.Entity, id, health.HasConfirmedValue ? health.Value : sample.Health, total);
            if (health.HasConfirmedValue)
                monsters.Add(new MonsterReading(slot, id, sample.Entity, health.Value, null, total, visibleLoss)
                {
                    Parts = MonsterPartHealth.Supported(id)
                        ? MonsterPartHealth.From(MonsterPartHealthReader.Read(read, engine, slot), id, sample.Entity)
                        : Array.Empty<MonsterPartReading>()
                });
        }
        if (Context() != before) return Clear("Transition détectée — données invalidées.");
        // No validated max HP/status/projection reader: never derive max from first observed HP.
        var channels = ObservedDamageChannels.From(tracker, milliseconds);
        var party = members.Select((m, i) => m == null ? null : new PartyReading(i, m.Name, m.Human,
            m.Resistances, null, null)).OfType<PartyReading>().ToArray();
        return new("Lecture seule · historique partiel · attribution prudente", monsters.ToArray(), party,
            monsters.Count > 0 ? channels.Total : null,
            monsters.Count > 0 ? channels.Dps : null,
            monsters.Count > 0 ? channels.Unassigned : null,
            monsters.Count > 0 ? channels.TeamEffect : null,
            monsters.Count > 0 ? channels.TeamEffectDps : null,
            monsters.Count > 0 ? channels.UnassignedDps : null);
    }
}
