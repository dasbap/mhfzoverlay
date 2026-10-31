namespace MHFZ_Overlay.MemoryTests;

using MHFZ_Overlay.Services.Memory;
using Xunit;

public class MultiplayerAttributionTests
{
    [Fact]
    public void TonfaCounterEdgesAreConsumedInOrderWhenTheNextHitPrecedesPreviousHpConsumption()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 94, 20000, null, new ushort[4], 0, true);
        tracker.Observe(1, 94, 20000, null, new ushort[4], 30, true);
        tracker.Observe(1, 94, 20000, 0, new ushort[] { 36, 0, 0, 0 }, 40, true);
        tracker.Observe(1, 94, 19982, 0, new ushort[] { 85, 0, 0, 0 }, 70, true);
        tracker.Observe(1, 94, 19958, 0, new ushort[] { 85, 0, 0, 0 }, 100, true);
        tracker.Observe(1, 94, 19958, 0, new ushort[] { 85, 0, 0, 0 }, 135, true);
        Assert.Equal(42, tracker.Damage[0]);
        Assert.Equal(0, tracker.UnassignedDamage);
        tracker.Observe(1, 94, 19952, 0, new ushort[] { 85, 0, 0, 0 }, 150, true);
        tracker.Observe(1, 94, 19952, 0, new ushort[] { 85, 0, 0, 0 }, 185, true);
        Assert.Equal(42, tracker.Damage[0]);
        Assert.Equal(6, tracker.UnassignedDamage);
    }

    [Fact]
    public void ARecentCounterChangeCannotAlsoAttributeTheFollowingPeriodicLoss()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 94, 10000, null, new ushort[4], 0, true);
        tracker.Observe(1, 94, 10000, null, new ushort[4], 30, true);
        ushort[] counters = { 0, 800, 0, 0 };
        tracker.Observe(1, 94, 9600, 1, counters, 40, true);
        tracker.Observe(1, 94, 9546, 1, counters, 55, true);
        tracker.Observe(1, 94, 9546, 1, counters, 90, true);
        Assert.Equal(400, tracker.Damage[1]);
        Assert.Equal(54, tracker.UnassignedDamage);
    }

    [Theory]
    [InlineData(17063)]
    [InlineData(32767)]
    public void StalledOrCappedCounterCannotConfirmAnOldOnlineDescriptor(ushort counter)
    {
        var tracker = new ObservedHealthDamageTracker();
        ushort[] counters = { 18971, counter, 0, 0 };
        for (int time = 0; time <= 180; time += 30)
            tracker.Observe(1, 94, 449, 1, counters, time, true);
        tracker.Observe(1, 94, 395, 1, counters, 200, true);
        tracker.Observe(1, 94, 395, 1, counters, 240, true);
        Assert.Equal(54, tracker.UnassignedDamage);
        Assert.Equal(new long[4], tracker.Damage);
    }

    [Fact]
    public void FreshSingleActorEvidenceCountsHealthLossRatherThanRawCounterDelta()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 38, 12600, null, new ushort[4], 0, true);
        tracker.Observe(1, 38, 12600, null, new ushort[4], 30, true);
        ushort[] counters = { 684, 0, 0, 0 };
        tracker.Observe(1, 38, 12293, 0, counters, 40, true);
        tracker.Observe(1, 38, 12293, 0, counters, 75, true);
        Assert.Equal(307, tracker.Damage[0]);
        Assert.Equal(0, tracker.UnassignedDamage);
    }

    [Fact]
    public void MixedContributionsRemainUnassignedEvenWithAFreshLastOwner()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 94, 10000, null, new ushort[4], 0, true);
        tracker.Observe(1, 94, 10000, null, new ushort[4], 30, true);
        tracker.Observe(1, 94, 9000, 1, new ushort[] { 1200, 800, 0, 0 }, 40, true);
        tracker.Observe(1, 94, 9000, 1, new ushort[] { 1200, 800, 0, 0 }, 75, true);
        Assert.Equal(1000, tracker.UnassignedDamage);
        Assert.Equal(new long[4], tracker.Damage);
    }
}
