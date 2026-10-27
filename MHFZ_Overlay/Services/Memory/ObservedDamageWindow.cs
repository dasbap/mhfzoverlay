namespace MHFZ_Overlay.Services.Memory;

using System.Collections.Generic;

/// <summary>Recent THP rates: players 0..3, unknown source 4, confirmed team effects 5.</summary>
public sealed class ObservedDamageWindow
{
    public const int DurationMilliseconds = 5000;
    private readonly Queue<(long Time, int Channel, int Damage)> samples = new ();

    public void Add(long milliseconds, int channel, int damage)
    {
        if (channel < 0 || channel > 5 || damage <= 0) return;
        this.samples.Enqueue((milliseconds, channel, damage));
        this.Trim(milliseconds);
    }

    public double[] Rates(long milliseconds)
    {
        this.Trim(milliseconds);
        var result = new double[6];
        foreach (var sample in this.samples)
            if (sample.Time > milliseconds - DurationMilliseconds && sample.Time <= milliseconds)
                result[sample.Channel] += sample.Damage / (DurationMilliseconds / 1000.0);
        return result;
    }

    public void Reset() => this.samples.Clear();

    private void Trim(long milliseconds)
    {
        while (this.samples.TryPeek(out var sample) && sample.Time <= milliseconds - DurationMilliseconds)
            this.samples.Dequeue();
    }
}
