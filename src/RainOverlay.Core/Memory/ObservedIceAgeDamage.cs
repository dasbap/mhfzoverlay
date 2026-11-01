namespace MHFZ_Overlay.Services.Memory;

using System;

/// <summary>Matches a visible deferred accumulator consumption to an exact HP loss.</summary>
public sealed class ObservedIceAgeDamage
{
    public readonly record struct Evidence(bool Consumed, int? NativeActor, bool IsPeriodicDamage = false,
        long? DamageMilliseconds = null);
    private long entity, firstPending, lastRead;
    private int? health;
    private RainIceAgeDamageReader.Sample? pending;
    private bool ambiguous;
    private bool sourceAmbiguous;
    private int? pendingHealth;
    private long? damageMilliseconds;

    public Evidence Observe(long entity, int hp, RainIceAgeDamageReader.Sample? sample, long milliseconds)
    {
        if (this.entity != entity) this.Reset();
        this.entity = entity;
        bool gap = this.health.HasValue && (milliseconds - this.lastRead > 100 || milliseconds < this.lastRead);
        var result = new Evidence(false, null);
        if (sample == null)
        {
            if (this.pending != null) this.ambiguous = true;
        }
        else if (sample.RawDamage > 0)
        {
            if (this.pending == null)
            {
                this.pending = sample;
                this.firstPending = milliseconds;
                this.pendingHealth = hp;
                this.damageMilliseconds = null;
                this.ambiguous = gap || !this.health.HasValue || this.health.Value != hp;
                this.sourceAmbiguous = !sample.NativeActor.HasValue;
            }
            else
            {
                if (this.pending.RawDamage != sample.RawDamage || this.pending.Defense != sample.Defense)
                    this.ambiguous = true;
                if (this.pending.NativeActor != sample.NativeActor) this.sourceAmbiguous = true;
                this.ObservePendingHealth(hp, milliseconds);
            }
            if (gap || milliseconds - this.firstPending > 100) this.ambiguous = true;
        }
        else if (this.pending != null)
        {
            this.ObservePendingHealth(hp, milliseconds);
            int expected = Math.Max(1, (int)(this.pending.RawDamage * this.pending.Defense));
            bool exact = !gap && !this.ambiguous && milliseconds - this.firstPending <= 100
                && sample.Defense == this.pending.Defense && this.health.HasValue
                && this.pendingHealth.HasValue && this.pendingHealth.Value - hp == expected
                && this.damageMilliseconds.HasValue;
            result = new Evidence(true, exact && !this.sourceAmbiguous ? this.pending.NativeActor : null,
                exact, exact ? this.damageMilliseconds : null);
            this.pending = null;
            this.ambiguous = false;
            this.sourceAmbiguous = false;
            this.pendingHealth = null;
            this.damageMilliseconds = null;
        }
        this.health = hp;
        this.lastRead = milliseconds;
        return result;
    }

    public void Reset()
    {
        this.entity = this.firstPending = this.lastRead = 0;
        this.health = null;
        this.pending = null;
        this.ambiguous = false;
        this.sourceAmbiguous = false;
        this.pendingHealth = null;
        this.damageMilliseconds = null;
    }

    private void ObservePendingHealth(int hp, long milliseconds)
    {
        if (!this.health.HasValue || this.health.Value == hp) return;
        if (hp > this.health.Value || this.damageMilliseconds.HasValue) this.ambiguous = true;
        else this.damageMilliseconds = milliseconds;
    }
}
