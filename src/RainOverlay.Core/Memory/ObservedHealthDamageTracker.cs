namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Attributes observed THP loss, without depending on the capped contribution counters.</summary>
public sealed class ObservedHealthDamageTracker
{
    private readonly Dictionary<(long Entity, int Monster), Encounter> encounters = new ();
    private readonly ObservedDamageWindow recentDamage = new ();
    public long[] Damage { get; } = new long[4];
    public long UnassignedDamage { get; private set; }
    public long TeamEffectDamage { get; private set; }
    public long OverallDamage => this.Damage.Sum() + this.TeamEffectDamage + this.UnassignedDamage;
    public bool PartialHistory { get; private set; }
    public long? FirstDamageMilliseconds { get; private set; }

    public double[] RecentDps(long milliseconds) => this.recentDamage.Rates(milliseconds);

    public double SecondsSinceFirstDamage(long milliseconds) => this.FirstDamageMilliseconds.HasValue
        ? Math.Max(0, (milliseconds - this.FirstDamageMilliseconds.Value) / 1000.0) : 0;

    public void Observe(long entity, int monster, int hp, int? actor, ushort[] counters, long milliseconds,
        bool requireContributionEvidence = false, bool confirmedDeferredSource = false,
        bool confirmedTeamEffect = false, long? confirmedTeamEffectAt = null)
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
        if (gap) confirmedTeamEffect = false;
        if (confirmedTeamEffect) actor = null;
        if (confirmedTeamEffect && confirmedTeamEffectAt.HasValue && confirmedTeamEffectAt.Value != milliseconds)
        {
            // The accumulator can clear one frame after HP changed. Amend only
            // that exact observation while it is still awaiting confirmation.
            // Published/accepted damage is never retracted or counted again.
            int pendingCount = encounter.Pending.Count;
            for (int i = 0; i < pendingCount; i++)
            {
                var pending = encounter.Pending.Dequeue();
                if (pending.Time == confirmedTeamEffectAt.Value && pending.Hp == hp)
                    pending = pending with { Actor = null, TeamEffect = true };
                encounter.Pending.Enqueue(pending);
            }
            confirmedTeamEffect = false;
        }
        for (int i = 0; i < 4; i++)
        {
            if (encounter.Counters != null && counters[i] > encounter.Counters[i])
            {
                encounter.Contributors[i] = milliseconds;
                encounter.AttributionEvidence[i].Enqueue(milliseconds);
            }
            while (encounter.AttributionEvidence[i].TryPeek(out var evidenceTime)
                && milliseconds - evidenceTime > 60)
                encounter.AttributionEvidence[i].Dequeue();
        }
        encounter.Counters = (ushort[])counters.Clone();
        if (actor < 0 || actor > 3 || gap) actor = null;
        // Online HP synchronizations may retain a collision descriptor from an
        // earlier hit, including after a cart. A valid owner pointer alone does
        // not tie that actor to the new HP loss. Capped/stalled counters provide
        // no fresh evidence either; keep these losses unassigned in human parties.
        if (requireContributionEvidence && !confirmedDeferredSource && actor.HasValue
            && encounter.AttributionEvidence[actor.Value].Count == 0)
            actor = null;
        // The contribution counters update just before HP consumption. Use their
        // changes only to reject mixed hits, never as the amount of damage.
        if (actor.HasValue && !confirmedDeferredSource)
            for (int i = 0; i < 4; i++)
                if (i != actor.Value && encounter.Contributors[i].HasValue
                    && milliseconds - encounter.Contributors[i]!.Value <= 60)
                {
                    actor = null;
                    break;
                }

        if (encounter.LastObserved != hp)
        {
            encounter.Pending.Enqueue(new Sample(hp, actor, milliseconds, confirmedTeamEffect));
            if (requireContributionEvidence && !confirmedDeferredSource && actor.HasValue)
                encounter.AttributionEvidence[actor.Value].Dequeue();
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
                    this.FirstDamageMilliseconds ??= sample.Time;
                    this.recentDamage.Add(sample.Time, sample.TeamEffect ? 5 : sample.Actor ?? 4, loss);
                    if (sample.TeamEffect) this.TeamEffectDamage += loss;
                    else if (sample.Actor.HasValue) this.Damage[sample.Actor.Value] += loss;
                    else this.UnassignedDamage += loss;
                }
            }
            encounter.Accepted = sample.Hp;
        }
    }

    public double Dps(int actor, double questSeconds) => actor >= 0 && actor < 4
        && double.IsFinite(questSeconds) && questSeconds > 0 ? this.Damage[actor] / questSeconds : 0;

    public void NewEncounter() => this.encounters.Clear();
    public void ForgetEncounter(long entity, int monster) => this.encounters.Remove((entity, monster));

    public void Reset()
    {
        this.encounters.Clear();
        Array.Clear(this.Damage, 0, this.Damage.Length);
        this.UnassignedDamage = 0;
        this.TeamEffectDamage = 0;
        this.PartialHistory = false;
        this.FirstDamageMilliseconds = null;
        this.recentDamage.Reset();
    }

    private sealed class Encounter
    {
        public int? Accepted, LastObserved;
        public long? LastRead;
        public ushort[]? Counters;
        public long?[] Contributors { get; } = new long?[4];
        public Queue<long>[] AttributionEvidence { get; } = { new (), new (), new (), new () };
        public Queue<Sample> Pending { get; } = new ();
    }

    private sealed record Sample(int Hp, int? Actor, long Time, bool TeamEffect);
}
