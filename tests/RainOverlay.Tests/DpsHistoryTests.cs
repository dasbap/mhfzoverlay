using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;
public class DpsHistoryTests
{
    private static OverlaySnapshot Sample(long loss, double dps, double? player = null) => new("ok",
        new[] { new MonsterReading(0, 94, 0x30000000, 900, null, loss, null) },
        new[] { new PartyReading(1, "Hunter", true, null, player.HasValue ? loss : null, player) }, loss, dps);

    [Fact]
    public void MissingDataClearsTheCurveInsteadOfFabricatingZeros()
    {
        var history = new DpsHistory();
        history.Observe(Sample(100, 20), 0);
        history.Observe(OverlaySnapshot.Empty("town"), 250);
        Assert.Empty(history.Points);
    }

    [Fact]
    public void ObservedZeroIsValidButUnknownPlayerIsNotZero()
    {
        var history = new DpsHistory(); history.Observe(Sample(0, 0), 0);
        var point = Assert.Single(history.Points);
        Assert.Equal(0, point.Total);
        Assert.All(point.Players, value => Assert.Null(value));
    }

    [Fact]
    public void KeepsEstimatedPlayersSeparateFromTheObservedTotal()
    {
        var history = new DpsHistory(); history.Observe(Sample(100, 20, 12), 0);
        var point = Assert.Single(history.Points);
        Assert.Equal(20, point.Total); Assert.Equal(12, point.Players[1]); Assert.Null(point.Players[0]);
    }

    [Fact]
    public void HistoryIsBoundedAndDoesNotRepeatSamplesOnUiRefresh()
    {
        var history = new DpsHistory();
        for (int now = 0; now <= 120000; now += 50) history.Observe(Sample(now, 20), now);
        Assert.Equal(241, history.Points.Count);
        Assert.Equal(60000, history.Points[0].Milliseconds);
        Assert.Equal(120000, history.Points[^1].Milliseconds);
    }

    [Fact]
    public void NewEncounterAndClockReversalDoNotJoinUnrelatedCurves()
    {
        var history = new DpsHistory(); history.Observe(Sample(100, 20), 1000);
        history.Observe(Sample(0, 0), 1250);
        Assert.Equal(0, Assert.Single(history.Points).Total);
        history.Observe(Sample(1, 1), 500);
        Assert.Equal(500, Assert.Single(history.Points).Milliseconds);
    }

    [Theory]
    [InlineData(double.NaN)] [InlineData(double.PositiveInfinity)] [InlineData(-1)]
    public void InvalidRatesAreHidden(double value)
    {
        var history = new DpsHistory(); history.Observe(Sample(10, value), 0);
        Assert.Empty(history.Points);
    }
}
