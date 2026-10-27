namespace MHFZ_Overlay.MemoryTests;

using System.Linq;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class TeamOverallDamageTests
{
    [Fact]
    public void OverallContainsPlayersDotsAndUnknownDamageExactlyOnce()
    {
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        tracker.Observe(1, 149, 500, null, counters, 0);
        tracker.Observe(1, 149, 500, null, counters, 30);
        tracker.Observe(1, 149, 400, 0, counters, 40);
        tracker.Observe(1, 149, 400, 0, counters, 70);
        tracker.Observe(1, 149, 394, 2, counters, 80, confirmedTeamEffect: true);
        tracker.Observe(1, 149, 394, 2, counters, 110);
        tracker.Observe(1, 149, 390, null, counters, 120);
        tracker.Observe(1, 149, 390, null, counters, 150);
        Assert.Equal(100, tracker.Damage[0]);
        Assert.Equal(0, tracker.Damage[2]);
        Assert.Equal(6, tracker.TeamEffectDamage);
        Assert.Equal(4, tracker.UnassignedDamage);
        Assert.Equal(110, tracker.OverallDamage);
        var recent = tracker.RecentDps(200);
        Assert.Equal(20, recent[0]);
        Assert.Equal(0.8, recent[4], 8);
        Assert.Equal(1.2, recent[5], 8);
        Assert.Equal(22, recent.Sum(), 8);
        tracker.NewEncounter();
        Assert.Equal(110, tracker.OverallDamage);
        tracker.Reset();
        Assert.Equal(0, tracker.OverallDamage);
        Assert.Equal(0, tracker.TeamEffectDamage);
        Assert.All(tracker.RecentDps(200), value => Assert.Equal(0, value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void ConfirmedIceAgeBelongsToTeamWithoutRequiringAPlayerOwner(int? source)
    {
        var ice = new ObservedIceAgeDamage();
        ice.Observe(1, 1000, new(0, 0.5f, null), 0);
        ice.Observe(1, 1000, new(13, 0.5f, source), 10);
        var evidence = ice.Observe(1, 994, new(0, 0.5f, null), 40);
        Assert.True(evidence.IsPeriodicDamage);
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[] { 32767, 32767, 32767, 32767 };
        tracker.Observe(1, 149, 1000, null, counters, 0, true);
        tracker.Observe(1, 149, 1000, null, counters, 30, true);
        tracker.Observe(1, 149, 994, evidence.NativeActor, counters, 40,
            requireContributionEvidence: true, confirmedTeamEffect: evidence.IsPeriodicDamage);
        tracker.Observe(1, 149, 994, null, counters, 70, true);
        tracker.Observe(1, 149, 994, null, counters, 90, true);
        Assert.Equal(6, tracker.TeamEffectDamage);
        Assert.Equal(6, tracker.OverallDamage);
        Assert.Equal(0, tracker.UnassignedDamage);
        Assert.All(tracker.Damage, damage => Assert.Equal(0, damage));
    }

    [Theory]
    [InlineData(26, 40, 0.5f)]
    [InlineData(6, 200, 0.5f)]
    [InlineData(8, 40, 0.639f)]
    public void MixedDamageGapsAndChangedDefenseDoNotBecomeConfirmedDots(int loss, long time, float defense)
    {
        var ice = new ObservedIceAgeDamage();
        ice.Observe(1, 1000, new(0, 0.5f, null), 0);
        ice.Observe(1, 1000, new(13, 0.5f, null), 10);
        var evidence = ice.Observe(1, 1000 - loss, new(0, defense, null), time);
        Assert.False(evidence.IsPeriodicDamage);
        Assert.Null(evidence.NativeActor);
    }

    [Fact]
    public void ASamplingGapKeepsTheWholeLossUnknownEvenWithAStaleDotFlag()
    {
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        tracker.Observe(1, 149, 500, null, counters, 0);
        tracker.Observe(1, 149, 500, null, counters, 30);
        tracker.Observe(1, 149, 494, 0, counters, 200, confirmedTeamEffect: true);
        tracker.Observe(1, 149, 494, null, counters, 230);
        Assert.Equal(6, tracker.UnassignedDamage);
        Assert.Equal(0, tracker.TeamEffectDamage);
        Assert.Equal(6, tracker.OverallDamage);
    }
}
