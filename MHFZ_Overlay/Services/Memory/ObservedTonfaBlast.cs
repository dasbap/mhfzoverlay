namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Linq;

/// <summary>Recognizes a whole HP loss from native tonfa stack consumption, not a player.</summary>
public sealed class ObservedTonfaBlast
{
    public readonly record struct Evidence(bool Confirmed, long? DamageMilliseconds);
    private long entity, lastRead, started;
    private int health, baseline, expected;
    private RainTonfaBlastReader.Sample? previous, pending;
    private int[]? pendingRaw;

    public Evidence Observe(long entity, int hp, RainTonfaBlastReader.Sample? sample, long milliseconds)
    {
        if (this.entity != entity) this.Reset();
        this.entity = entity;
        if (!Valid(sample) || (this.previous != null && (milliseconds < this.lastRead || milliseconds - this.lastRead > 100)))
        {
            this.pending = null;
            this.previous = Valid(sample) ? sample : null;
            this.health = hp;
            this.lastRead = milliseconds;
            return default;
        }

        var result = default(Evidence);
        var before = this.previous;
        if (before != null)
        {
            bool changed = !before.Explosions.SequenceEqual(sample!.Explosions);
            if (this.pending != null)
            {
                bool stable = !changed && milliseconds - this.started <= 100
                    && SameParameters(this.pending, sample!) && !sample!.OtherDamage && sample.DescriptorCleared
                    && (sample.PendingDamage.All(value => value == 0)
                        || sample.PendingDamage.Select(value => (int)value).SequenceEqual(this.pendingRaw!));
                if (stable && this.baseline - hp == this.expected)
                    result = new Evidence(true, milliseconds);
                if (!stable || hp != this.health || result.Confirmed) this.pending = null;
            }
            else if (changed && !before.OtherDamage && !sample!.OtherDamage && sample.DescriptorCleared
                && before.PendingDamage.All(value => value == 0) && SameParameters(before, sample))
            {
                var raw = ExpectedRaw(before, sample);
                if (raw != null && (sample.PendingDamage.All(value => value == 0)
                    || sample.PendingDamage.Select(value => (int)value).SequenceEqual(raw)))
                {
                    int amount = raw.Where(value => value > 0).Sum(value => Math.Max(1, (int)(value * sample.Defense)));
                    // Overkill and mixed batches are deliberately not inferred.
                    if (amount > 0 && amount <= this.health)
                    {
                        if (this.health - hp == amount) result = new Evidence(true, milliseconds);
                        else if (hp == this.health)
                        {
                            this.pending = sample;
                            this.pendingRaw = raw;
                            this.baseline = hp;
                            this.expected = amount;
                            this.started = milliseconds;
                        }
                    }
                }
            }
        }
        this.previous = sample;
        this.health = hp;
        this.lastRead = milliseconds;
        return result;
    }

    public void Reset()
    {
        this.entity = this.lastRead = this.started = 0;
        this.health = this.baseline = this.expected = 0;
        this.previous = this.pending = null;
        this.pendingRaw = null;
    }

    private static int[]? ExpectedRaw(RainTonfaBlastReader.Sample before, RainTonfaBlastReader.Sample after)
    {
        var result = new int[8];
        for (int part = 0; part < 9; part++)
        {
            if (before.Explosions[part] == after.Explosions[part]) continue;
            if (before.Explosions[part] == byte.MaxValue || after.Explosions[part] != before.Explosions[part] + 1
                || before.Stacks[part] == 0 || after.Stacks[part] != 0) return null;
            int mapped = after.PartMap[part];
            if (mapped < 0 || mapped >= 9) return null;
            float scale = after.Scales[mapped];
            if (!float.IsFinite(scale) || scale <= 0 || scale > 1) return null;
            int raw = (int)(after.MaximumHealth * scale);
            if (raw <= 0 || raw > short.MaxValue) return null;
            for (int target = 0; target < 8; target++)
                if (after.PartMap[target] == part)
                {
                    result[target] += raw;
                    if (result[target] > short.MaxValue) return null;
                }
        }
        return result;
    }

    private static bool SameParameters(RainTonfaBlastReader.Sample a, RainTonfaBlastReader.Sample b)
        => a.MaximumHealth == b.MaximumHealth && a.Defense == b.Defense
            && a.PartMap.SequenceEqual(b.PartMap) && a.Scales.SequenceEqual(b.Scales);

    private static bool Valid(RainTonfaBlastReader.Sample? sample)
        => sample is { MaximumHealth: > 0 and <= short.MaxValue, PartMap.Length: 9, Scales.Length: 9,
            Stacks.Length: 9, Explosions.Length: 9, PendingDamage.Length: 8 }
            && float.IsFinite(sample.Defense) && sample.Defense > 0 && sample.Defense <= 100;
}
