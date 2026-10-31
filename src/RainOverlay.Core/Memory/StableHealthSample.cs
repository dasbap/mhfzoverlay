namespace MHFZ_Overlay.Services.Memory;

/// <summary>Confirms health across separate frames. Never infers a maximum.</summary>
public sealed class StableHealthSample
{
    private int? pending;
    private long since;

    public int Value { get; private set; }
    public bool HasConfirmedValue { get; private set; }

    public int Observe(int? health, long milliseconds)
    {
        if (health == null) { this.Reset(); return this.Value; }
        if (this.pending != health)
        {
            this.pending = health;
            this.since = milliseconds;
        }
        else if (milliseconds - this.since >= 30)
        {
            this.Value = health.Value;
            this.HasConfirmedValue = true;
        }

        return this.Value;
    }

    public void Reset()
    {
        this.Value = 0;
        this.HasConfirmedValue = false;
        this.pending = null;
    }
}
