using MHFZ_Overlay.Services.Memory;

namespace RainOverlay.Core;

public sealed record ObservedDamageChannels(long Total, double Dps, long TeamEffect, double TeamEffectDps,
    long Unassigned, double UnassignedDps)
{
    public static ObservedDamageChannels From(ObservedHealthDamageTracker tracker, long milliseconds)
    {
        var rates = tracker.RecentDps(milliseconds);
        return new(tracker.OverallDamage, rates.Sum(), tracker.TeamEffectDamage, rates[5],
            tracker.UnassignedDamage, rates[4]);
    }
}
