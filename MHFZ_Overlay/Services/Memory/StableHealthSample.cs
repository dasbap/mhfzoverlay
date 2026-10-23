namespace MHFZ_Overlay.Services.Memory;

/// <summary>Confirms health across separate frames so rekeying cannot pollute the observed maximum.</summary>
public sealed class StableHealthSample
{
    private int? pending;
    private long since;

    public int Value { get; private set; }

    public int Observe(int? health, long milliseconds)
    {
        if (health == null) return this.Value;
        if (this.pending != health)
        {
            this.pending = health;
            this.since = milliseconds;
        }
        else if (milliseconds - this.since >= 30)
        {
            this.Value = health.Value;
        }

        return this.Value;
    }

    public void Reset()
    {
        this.Value = 0;
        this.pending = null;
    }
}
