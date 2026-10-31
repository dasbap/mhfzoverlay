using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;
public class FloatingDamageTests
{
    private static OverlaySnapshot Sample(long loss, int? last = null, long entity = 0x30000000) => new("ok",
        new[] { new MonsterReading(0, 94, entity, 900, null, loss, last) }, Array.Empty<PartyReading>(), loss, 20);

    [Fact]
    public void AttachingMidFightDoesNotReplayPastDamage()
    {
        var feed = new FloatingDamageFeed(); feed.Observe(Sample(500), 0, true);
        Assert.Empty(feed.Visible(0));
        feed.Observe(Sample(530), 50, true);
        Assert.Equal(30, Assert.Single(feed.Visible(50)).Amount);
    }
    [Fact]
    public void PersistentLastLossAndUiRefreshNeverDuplicateNumbers()
    {
        var feed = new FloatingDamageFeed(); feed.Observe(Sample(0), 0, true);
        for (int now = 50; now <= 500; now += 50) feed.Observe(Sample(80, 80), now, true);
        Assert.Equal(80, Assert.Single(feed.Visible(500)).Amount);
        Assert.Empty(feed.Visible(850));
    }
    [Fact]
    public void RapidLossesAreMergedWithoutExtendingTheirLifetime()
    {
        var feed = new FloatingDamageFeed(); feed.Observe(Sample(0), 0, true);
        feed.Observe(Sample(20), 50, true); feed.Observe(Sample(50), 100, true);
        var number = Assert.Single(feed.Visible(100));
        Assert.Equal(50, number.Amount); Assert.Equal(50, number.CreatedAt);
        Assert.Empty(feed.Visible(850));
    }
    [Fact]
    public void AtMostThreeNumbersRemainVisibleDuringRapidCombat()
    {
        var feed = new FloatingDamageFeed(); feed.Observe(Sample(0), 0, true);
        for (int now = 150; now <= 750; now += 150) feed.Observe(Sample(now), now, true);
        var visible = feed.Visible(750);
        Assert.Equal(3, visible.Count); Assert.Equal(450, visible[0].CreatedAt);
        Assert.All(visible, p => Assert.Equal(150, p.Amount));
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DisableOrUnavailableDataImmediatelyClearsEverything(bool missing)
    {
        var feed = new FloatingDamageFeed(); feed.Observe(Sample(0), 0, true);
        feed.Observe(Sample(20), 50, true);
        feed.Observe(missing ? OverlaySnapshot.Empty("town") : Sample(20), 100, missing);
        Assert.Empty(feed.Visible(100));
        feed.Observe(Sample(100), 150, true);
        Assert.Empty(feed.Visible(150));
    }
    [Fact]
    public void MissingMonsterAndEntityReplacementDoNotTransferDamage()
    {
        var feed = new FloatingDamageFeed(); feed.Observe(Sample(0), 0, true);
        feed.Observe(Sample(20), 50, true);
        feed.Observe(Sample(100, entity: 0x31000000), 100, true);
        Assert.Empty(feed.Visible(100));
        feed.Observe(Sample(110, entity: 0x31000000), 150, true);
        Assert.Equal(10, Assert.Single(feed.Visible(150)).Amount);
    }
    [Fact]
    public void CounterResetAndLongGapsNeverBecomeAnArtificialHit()
    {
        var feed = new FloatingDamageFeed(); feed.Observe(Sample(100), 0, true);
        feed.Observe(Sample(0), 50, true); Assert.Empty(feed.Visible(50));
        feed.Observe(Sample(500), 1000, true); Assert.Empty(feed.Visible(1000));
        feed.Observe(Sample(510), 1050, true);
        Assert.Equal(10, Assert.Single(feed.Visible(1050)).Amount);
    }
    [Fact]
    public void InactivePlayersAreNeverGuessedFromObservedLoss()
    {
        var feed = new FloatingDamageFeed(); feed.Observe(Sample(0), 0, true);
        feed.Observe(Sample(100), 50, true);
        var number = Assert.Single(feed.Visible(50));
        Assert.Equal(94, number.MonsterId); Assert.Equal(100, number.Amount);
    }
}
