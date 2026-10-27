namespace MHFZ_Overlay.MemoryTests;

using MHFZ_Overlay.Services.Memory;
using Xunit;

public class ObservedDamageClockTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(2)]
    public void FirstConfirmedHpLossStartsACommonClockAtTheObservationTime(int? actor)
    {
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        tracker.Observe(1, 149, 1000, null, counters, 0);
        tracker.Observe(1, 149, 1000, null, counters, 30);
        Assert.Null(tracker.FirstDamageMilliseconds);
        Assert.Equal(0, tracker.SecondsSinceFirstDamage(1000));
        tracker.Observe(1, 149, 900, actor, counters, 2000);
        Assert.Null(tracker.FirstDamageMilliseconds);
        tracker.Observe(1, 149, 900, actor, counters, 2030);
        Assert.Equal(2000L, tracker.FirstDamageMilliseconds);
        Assert.Equal(2, tracker.SecondsSinceFirstDamage(4000));
        Assert.Equal(0, tracker.SecondsSinceFirstDamage(1999));
        tracker.NewEncounter();
        Assert.Equal(2000L, tracker.FirstDamageMilliseconds);
        tracker.Reset();
        Assert.Null(tracker.FirstDamageMilliseconds);
        Assert.Equal(0, tracker.SecondsSinceFirstDamage(5000));
    }

    [Fact]
    public void ARejectedDecodeDoesNotStartTheClock()
    {
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        tracker.Observe(1, 149, 1000, null, counters, 0);
        tracker.Observe(1, 149, 1000, null, counters, 30);
        tracker.Observe(1, 149, 600, null, counters, 40);
        tracker.Observe(1, 149, 1000, null, counters, 50);
        tracker.Observe(1, 149, 1000, null, counters, 90);
        Assert.Null(tracker.FirstDamageMilliseconds);
        tracker.Observe(1, 149, 950, null, counters, 100);
        tracker.Observe(1, 149, 950, null, counters, 130);
        Assert.Equal(100L, tracker.FirstDamageMilliseconds);
    }
}
