namespace MHFZ_Overlay.MemoryTests;

using MHFZ_Overlay.Services.Memory;
using Xunit;

public class DeferredDotTimingTests
{
    [Fact]
    public void CapturedSeventyHpTickIsTeamDamageWhenHpChangesOneFrameBeforeClear()
    {
        var effect = new ObservedIceAgeDamage();
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        long? confirmedAt = null;
        foreach (var frame in new (long Time, int Hp, int Raw)[] {
            (0L, 1000, 0), (10L, 1000, 152), (30L, 1000, 152),
            (40L, 930, 152), (55L, 930, 0), (70L, 930, 0), (100L, 930, 0) })
        {
            var evidence = effect.Observe(1, frame.Hp, new(frame.Raw, 0.46199998f, null), frame.Time);
            if (evidence.IsPeriodicDamage) confirmedAt = evidence.DamageMilliseconds;
            tracker.Observe(1, 105, frame.Hp, null, counters, frame.Time,
                requireContributionEvidence: true, confirmedTeamEffect: evidence.IsPeriodicDamage,
                confirmedTeamEffectAt: evidence.DamageMilliseconds);
        }
        Assert.Equal(40L, confirmedAt);
        Assert.Equal(70, tracker.TeamEffectDamage);
        Assert.Equal(0, tracker.UnassignedDamage);
        Assert.Equal(70, tracker.OverallDamage);
        Assert.Equal(14, tracker.RecentDps(100)[5]);
        Assert.All(tracker.Damage, damage => Assert.Equal(0, damage));
    }

    [Fact]
    public void ProofArrivingAfterPublicationDoesNotRetractOrDuplicateDamage()
    {
        var effect = new ObservedIceAgeDamage();
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        foreach (var frame in new (long Time, int Hp, int Raw)[] {
            (0L, 1000, 0), (10L, 1000, 152), (30L, 1000, 152),
            (40L, 930, 152), (75L, 930, 152), (90L, 930, 0), (120L, 930, 0) })
        {
            var evidence = effect.Observe(1, frame.Hp, new(frame.Raw, 0.46199998f, null), frame.Time);
            tracker.Observe(1, 105, frame.Hp, null, counters, frame.Time,
                confirmedTeamEffect: evidence.IsPeriodicDamage, confirmedTeamEffectAt: evidence.DamageMilliseconds);
        }
        Assert.Equal(70, tracker.UnassignedDamage);
        Assert.Equal(0, tracker.TeamEffectDamage);
        Assert.Equal(70, tracker.OverallDamage);
    }

    [Fact]
    public void SeveralHpDropsDuringOnePendingCycleRemainUnknownEvenWhenTheirSumMatches()
    {
        var effect = new ObservedIceAgeDamage();
        effect.Observe(1, 1000, new(0, 0.5f, null), 0);
        effect.Observe(1, 1000, new(13, 0.5f, null), 10);
        effect.Observe(1, 997, new(13, 0.5f, null), 25);
        effect.Observe(1, 994, new(13, 0.5f, null), 40);
        var evidence = effect.Observe(1, 994, new(0, 0.5f, null), 55);
        Assert.False(evidence.IsPeriodicDamage);
        Assert.Null(evidence.DamageMilliseconds);
    }

    [Fact]
    public void AFirstPendingReadAfterTheHpDropDoesNotInventEarlierEvidence()
    {
        var effect = new ObservedIceAgeDamage();
        effect.Observe(1, 1000, new(0, 0.5f, null), 0);
        effect.Observe(1, 994, new(13, 0.5f, null), 10);
        var evidence = effect.Observe(1, 994, new(0, 0.5f, null), 25);
        Assert.False(evidence.IsPeriodicDamage);
    }
}
