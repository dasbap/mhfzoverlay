namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Linq;
using System.Threading;

/// <summary>Fast, read-only sampling independent of the UI refresh rate.</summary>
public sealed class RainHealthDamageSampler : IDisposable
{
    private readonly ReadOnlyProcessMemory memory;
    private readonly long engine;
    private readonly Timer timer;
    private bool disposed;
    private int quest, floor = -1;
    private long root;
    private int[] monsters = Array.Empty<int>();
    private long lastRosterRead;
    private readonly ObservedIceAgeDamage[] iceAge = { new (), new (), new (), new () };
    private readonly ObservedTonfaBlast[] tonfa = { new (), new (), new (), new () };
    public object Sync { get; } = new ();
    public ObservedHealthDamageTracker Tracker { get; } = new ();
    public bool[] Present { get; } = new bool[3];
    public string?[] Names { get; } = new string?[3];
    public bool[] Human { get; } = new bool[3];
    public RainPartyReader.Member?[] Members { get; } = new RainPartyReader.Member?[4];

    public RainHealthDamageSampler(int processId, long engine)
    {
        this.memory = new ReadOnlyProcessMemory(processId);
        this.engine = engine;
        this.timer = new Timer(this.Poll, null, 0, 10);
    }

    public void Configure(int quest, int floor, long root, int[] monsters)
    {
        lock (this.Sync)
        {
            if (this.quest != quest) this.Reset();
            else if (this.floor != floor || !this.monsters.SequenceEqual(monsters))
            {
                this.Tracker.NewEncounter();
                foreach (var effect in this.iceAge) effect.Reset();
                foreach (var effect in this.tonfa) effect.Reset();
            }
            this.quest = quest;
            this.floor = floor;
            this.root = root;
            this.monsters = (int[])monsters.Clone();
        }
    }

    public void Reset()
    {
        lock (this.Sync)
        {
            this.quest = 0;
            this.floor = -1;
            this.Tracker.Reset();
            foreach (var effect in this.iceAge) effect.Reset();
            foreach (var effect in this.tonfa) effect.Reset();
            Array.Clear(this.Present, 0, 3);
            Array.Clear(this.Names, 0, 3);
            Array.Clear(this.Human, 0, 3);
            Array.Clear(this.Members, 0, 4);
            this.lastRosterRead = 0;
        }
    }

    public void Dispose()
    {
        lock (this.Sync)
        {
            this.disposed = true;
            this.timer.Dispose();
            this.memory.Dispose();
        }
    }

    private void Poll(object? state)
    {
        // Skip overlapping callbacks instead of queuing work during loading.
        if (!Monitor.TryEnter(this.Sync)) return;
        try
        {
            if (this.disposed || this.quest == 0) return;
            var questBytes = this.memory.Read(this.engine + 0xEBEE53C, 2);
            if (questBytes == null || BitConverter.ToUInt16(questBytes, 0) != this.quest) return;
            long now = Environment.TickCount64;
            var context = this.memory.Read(this.engine + 0xE7FFF3C, 4);
            if (context == null) return;
            var local = this.memory.Read(BitConverter.ToUInt32(context, 0) + 0x23F8L, 1);
            if (local == null || local[0] > 3) return;
            if (now - this.lastRosterRead >= 500)
            {
                this.lastRosterRead = now;
                for (int native = 0; native < 4; native++)
                {
                    int logical = RainPartyReader.LogicalActor(native, local[0]);
                    var member = RainPartyReader.Read(this.memory.Read, this.engine, native);
                    this.Members[logical] = member;
                    if (logical == 0) continue;
                    int i = logical - 1;
                    this.Present[i] = member != null;
                    this.Names[i] = member?.Name;
                    this.Human[i] = member?.Human ?? false;
                }
            }
            for (int slot = 0; slot < this.monsters.Length && slot < 4; slot++)
            {
                if (this.monsters[slot] == 0) continue;
                var sample = RainHealthDamageReader.Read(this.memory.Read, this.engine, this.root, slot);
                if (sample == null) continue;
                var deferredSample = RainIceAgeDamageReader.Read(this.memory.Read, this.engine, sample.Entity);
                var tonfaSample = RainTonfaBlastReader.Read(this.memory.Read, this.engine, sample.Entity);
                if (HgeMonsterHealthReader.Read(this.memory.Read, this.engine, this.root, slot) != sample.Health)
                {
                    this.iceAge[slot].Observe(sample.Entity, sample.Health, null, now);
                    this.tonfa[slot].Observe(sample.Entity, sample.Health, null, now);
                    continue;
                }
                var deferred = this.iceAge[slot].Observe(sample.Entity, sample.Health, deferredSample, now);
                var blast = this.tonfa[slot].Observe(sample.Entity, sample.Health, tonfaSample, now);
                int? actor = sample.Actor;
                if (deferred.Consumed) actor = deferred.NativeActor;
                if (actor.HasValue)
                {
                    actor = RainPartyReader.LogicalActor(actor.Value, local[0]);
                    if (actor != 0 && !this.Present[actor.Value - 1]) actor = null;
                }
                this.Tracker.Observe(sample.Entity, this.monsters[slot], sample.Health, actor,
                    RainPartyReader.LogicalCounters(sample.Counters, local[0]), now,
                    requireContributionEvidence: this.Members[0] == null
                        || this.Members.Any(member => member is { Human: true } && member.NativeActor != local[0]),
                    confirmedDeferredSource: deferred.NativeActor.HasValue,
                    confirmedTeamEffect: deferred.IsPeriodicDamage || blast.Confirmed,
                    confirmedTeamEffectAt: blast.Confirmed ? blast.DamageMilliseconds : deferred.DamageMilliseconds);
            }
        }
        finally { Monitor.Exit(this.Sync); }
    }
}
