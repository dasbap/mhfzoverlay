namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Attributes observed THP loss, without depending on the capped contribution counters.</summary>
public sealed class ObservedHealthDamageTracker
{
    private readonly Dictionary<(long Entity, int Monster), Encounter> encounters = new ();
    public long[] Damage { get; } = new long[4];
    public long UnassignedDamage { get; private set; }
    public bool PartialHistory { get; private set; }

    public void Observe(long entity, int monster, int hp, int? actor, ushort[] counters, long milliseconds)
    {
        if (hp < 0 || hp > ushort.MaxValue || counters.Length != 4) return;
        var key = (entity, monster);
        if (!this.encounters.TryGetValue(key, out var encounter))
        {
            encounter = new Encounter();
            this.encounters.Add(key, encounter);
            if (counters.Any(x => x != 0)) this.PartialHistory = true;
        }

        bool gap = encounter.LastRead.HasValue && milliseconds - encounter.LastRead.Value > 100;
        if (gap) this.PartialHistory = true;
        for (int i = 0; i < 4; i++)
        {
            if (encounter.Counters != null && counters[i] > encounter.Counters[i])
                encounter.Contributors[i] = milliseconds;
        }
        encounter.Counters = (ushort[])counters.Clone();
        if (actor < 0 || actor > 3 || gap) actor = null;
        // The contribution counters update just before HP consumption. Use their
        // changes only to reject mixed hits, never as the amount of damage.
        if (actor.HasValue)
            for (int i = 0; i < 4; i++)
                if (i != actor.Value && encounter.Contributors[i].HasValue
                    && milliseconds - encounter.Contributors[i]!.Value <= 60)
                {
                    actor = null;
                    break;
                }

        if (encounter.LastObserved != hp)
        {
            encounter.Pending.Enqueue(new Sample(hp, actor, milliseconds));
            encounter.LastObserved = hp;
        }
        encounter.LastRead = milliseconds;

        // Delay attribution across separate frames, preserving the source at
        // the original HP change. A transient rekeying value must not become damage.
        while (encounter.Pending.TryPeek(out var sample) && milliseconds - sample.Time >= 30)
        {
            encounter.Pending.Dequeue();
            if (hp > sample.Hp || encounter.Pending.Any(x => x.Hp > sample.Hp)) continue;
            // A short high decode must not raise the baseline and turn its
            // recovery into fictitious damage. Baselines/increases need a plateau.
            if ((!encounter.Accepted.HasValue || sample.Hp > encounter.Accepted.Value)
                && (hp != sample.Hp || encounter.Pending.Any(x => x.Hp != sample.Hp))) continue;
            if (encounter.Accepted.HasValue)
            {
                int loss = encounter.Accepted.Value - sample.Hp;
                if (loss > 0)
                {
                    if (sample.Actor.HasValue) this.Damage[sample.Actor.Value] += loss;
                    else this.UnassignedDamage += loss;
                }
            }
            encounter.Accepted = sample.Hp;
        }
    }

    public double Dps(int actor, double questSeconds) => actor >= 0 && actor < 4
        && double.IsFinite(questSeconds) && questSeconds > 0 ? this.Damage[actor] / questSeconds : 0;

    public void NewEncounter() => this.encounters.Clear();

    public void Reset()
    {
        this.encounters.Clear();
        Array.Clear(this.Damage, 0, this.Damage.Length);
        this.UnassignedDamage = 0;
        this.PartialHistory = false;
    }

    private sealed class Encounter
    {
        public int? Accepted, LastObserved;
        public long? LastRead;
        public ushort[]? Counters;
        public long?[] Contributors { get; } = new long?[4];
        public Queue<Sample> Pending { get; } = new ();
    }

    private sealed record Sample(int Hp, int? Actor, long Time);
}
