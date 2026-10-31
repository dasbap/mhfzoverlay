namespace MHFZ_Overlay.Services.Memory;

using System;

/// <summary>Publishes each observed party total once, independently of local damage history.</summary>
public sealed class PartyDamagePublisher
{
    private readonly long[] published = new long[4];

    public int Collect(int actor, long total)
    {
        if (actor < 1 || actor > 3 || total < 0) return 0;
        long previous = this.published[actor];
        this.published[actor] = total;
        return total >= previous ? (int)Math.Min(int.MaxValue, total - previous) : 0;
    }

    public void Reset() => Array.Clear(this.published, 0, this.published.Length);
}
