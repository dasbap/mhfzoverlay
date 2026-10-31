namespace MHFZ_Overlay.MemoryTests;

using MHFZ_Overlay.Services.Memory;
using Xunit;

public class ObservedDamageWindowTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 2)]
    [InlineData(null, 4)]
    public void AOneHpLossRemainsVisibleWithoutChangingTheCumulativeMean(int? actor, int channel)
    {
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        tracker.Observe(1, 149, 500, null, counters, 0);
        tracker.Observe(1, 149, 500, null, counters, 30);
        tracker.Observe(1, 149, 499, actor, counters, 100);
        tracker.Observe(1, 149, 499, actor, counters, 130);
        tracker.Observe(1, 149, 499, actor, counters, 150);
        Assert.Equal(0.2, tracker.RecentDps(200)[channel], 8);
        if (actor.HasValue)
        {
            Assert.Equal(1, tracker.Damage[actor.Value]);
            Assert.Equal(0.001, tracker.Dps(actor.Value, 1000), 8);
        }
        else Assert.Equal(1, tracker.UnassignedDamage);
        Assert.Equal(0, tracker.RecentDps(5100)[channel]);
        Assert.Equal(actor.HasValue ? 0 : 1, tracker.UnassignedDamage);
    }

    [Fact]
    public void ExpiringOneHitDoesNotRemoveALaterHitOrChangeItsSource()
    {
        var window = new ObservedDamageWindow();
        window.Add(100, 0, 10);
        window.Add(200, 4, 1);
        Assert.Equal(2, window.Rates(5099)[0]);
        Assert.Equal(0, window.Rates(5100)[0]);
        Assert.Equal(0.2, window.Rates(5100)[4], 8);
        Assert.Equal(0, window.Rates(5200)[4]);
    }

    [Fact]
    public void UnknownAndPlayerRatesUseTheSameFiveSecondDenominator()
    {
        var window = new ObservedDamageWindow();
        window.Add(1000, 0, 1);
        window.Add(1000, 1, 2);
        window.Add(1000, 4, 3);
        var rates = window.Rates(1000);
        Assert.Equal(0.2, rates[0], 8);
        Assert.Equal(0.4, rates[1], 8);
        Assert.Equal(0.6, rates[4], 8);
        Assert.Equal(0, rates[2]);
        window.Reset();
        Assert.All(window.Rates(1000), value => Assert.Equal(0, value));
    }

    [Fact]
    public void NewEncounterPreservesRecentQuestDamageButQuestResetClearsIt()
    {
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        tracker.Observe(1, 149, 500, null, counters, 0);
        tracker.Observe(1, 149, 500, null, counters, 30);
        tracker.Observe(1, 149, 499, null, counters, 100);
        tracker.Observe(1, 149, 499, null, counters, 130);
        tracker.NewEncounter();
        Assert.Equal(0.2, tracker.RecentDps(200)[4], 8);
        tracker.Reset();
        Assert.All(tracker.RecentDps(200), value => Assert.Equal(0, value));
    }
}
