namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;

/// <summary>Accumulates observed per-actor counter deltas; never treats a capped counter as zero DPS.</summary>
public sealed class CompanionDamageTracker
{
    private readonly Dictionary<(long Entity, int Monster, int Actor), int> previous = new ();
    public double[] EstimatedDamage { get; } = new double[3];
    public bool[] Saturated { get; } = new bool[3];
    public bool[] Seen { get; } = new bool[3];
    public bool HistoricalEstimate { get; private set; }
    public bool CounterReset { get; private set; }

    public void Observe(long entity, int monster, int actor, int counter, float defense)
    {
        if (actor < 1 || actor > 3 || counter < 0 || !float.IsFinite(defense) || defense <= 0) return;
        int slot = actor - 1;
        this.Seen[slot] = true;
        var key = (entity, monster, actor);
        if (counter >= short.MaxValue)
        {
            this.Saturated[slot] = true;
            this.previous[key] = counter;
            return;
        }
        int delta;
        if (!this.previous.TryGetValue(key, out int before))
        {
            delta = counter;
            if (counter > 0) this.HistoricalEstimate = true;
        }
        else if (counter < before)
        {
            this.CounterReset = true;
            delta = counter;
        }
        else delta = counter - before;
        this.previous[key] = counter;
        if (!this.Saturated[slot]) this.EstimatedDamage[slot] += delta * (double)defense;
    }

    public double? Dps(int slot, double questSeconds) => slot < 0 || slot >= 3 || !this.Seen[slot]
        || this.Saturated[slot] || !double.IsFinite(questSeconds) || questSeconds <= 0
            ? null : this.EstimatedDamage[slot] / questSeconds;

    public void Reset()
    {
        this.previous.Clear();
        Array.Clear(this.EstimatedDamage, 0, 3);
        Array.Clear(this.Saturated, 0, 3);
        Array.Clear(this.Seen, 0, 3);
        this.HistoricalEstimate = false;
        this.CounterReset = false;
    }
}
