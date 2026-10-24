namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;

/// <summary>Publishes each observed player THP once to the existing damage history.</summary>
public sealed class ObservedPlayerDamagePublisher
{
    private long published;

    public int Collect(long total, int frame, IDictionary<int, int> history)
    {
        if (total < 0) return 0;
        if (total < this.published) this.published = 0;
        int delta = (int)Math.Min(int.MaxValue, total - this.published);
        if (delta == 0) return 0;
        history.TryGetValue(frame, out int existing);
        history[frame] = checked(existing + delta);
        this.published += delta;
        return delta;
    }

    public void Reset() => this.published = 0;
}
