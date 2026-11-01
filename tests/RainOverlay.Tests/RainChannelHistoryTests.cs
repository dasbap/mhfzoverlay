using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class RainChannelHistoryTests
{
    [Fact]
    public void ChartKeepsObservedTotalTeamEffectsUnknownAndPlayersSeparate()
    {
        var snapshot = new OverlaySnapshot("simulated",
            new[] { new MonsterReading(0, 21, 1, 1000, null, 110, null) },
            new[] { new PartyReading(2, "player", true, null, 100, 20) },
            110, 22, 104, 6, 1.2, 20.8);
        var history = new DpsHistory(); history.Observe(snapshot, 1000);
        var point = Assert.Single(history.Points);
        Assert.Equal(22, point.Total);
        Assert.Equal(1.2, point.TeamEffect); Assert.Equal(20.8, point.Unassigned);
        Assert.All(point.Players, value => Assert.Null(value));
        Assert.Equal(point.Total, point.TeamEffect + point.Unassigned);
        history.Observe(OverlaySnapshot.Empty("closed"), 1250);
        Assert.Empty(history.Points);
    }

    [Theory]
    [InlineData(double.NaN)] [InlineData(double.PositiveInfinity)] [InlineData(-1)]
    public void InvalidEffectRatesAreHiddenRatherThanReplacedWithZero(double invalid)
    {
        var snapshot = new OverlaySnapshot("simulated", new[] { new MonsterReading(0, 21, 1, 1000, null, 10, null) },
            Array.Empty<PartyReading>(), 10, 2, 5, 5, invalid, invalid);
        var history = new DpsHistory(); history.Observe(snapshot, 1000);
        var point = Assert.Single(history.Points);
        Assert.Null(point.TeamEffect); Assert.Null(point.Unassigned);
    }

    [Fact]
    public void CandidateAttributionIsPublishedAsUnknownWithoutLosingObservedDamage()
    {
        var tracker = new MHFZ_Overlay.Services.Memory.ObservedHealthDamageTracker();
        var counters = new ushort[4];
        tracker.Observe(1, 21, 1000, null, counters, 0);
        tracker.Observe(1, 21, 1000, null, counters, 30);
        tracker.Observe(1, 21, 900, 2, counters, 40);
        tracker.Observe(1, 21, 900, 2, counters, 70);
        Assert.Equal(100, tracker.Damage[2]); // Internal candidate, not an authoritative event.
        var channels = ObservedDamageChannels.From(tracker, 70);
        Assert.Equal(100, channels.Total);
        Assert.Equal(100, channels.Unassigned);
        Assert.Equal(0, channels.TeamEffect);
        Assert.Equal(channels.Dps, channels.UnassignedDps);
    }
}
