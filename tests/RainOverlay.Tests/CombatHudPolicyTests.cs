using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;
public class CombatHudPolicyTests
{
    private static OverlaySnapshot Sample(long? loss = 0, double? dps = 0, long? personal = null, double? personalDps = null)
        => new("ok", new[] { new MonsterReading(0, 142, 0x30000000, 30000, null, loss ?? 0, null) },
            new[] { new PartyReading(0, "Hunter", true, new float[5], personal, personalDps) }, loss, dps);
    [Fact]
    public void ZeroDamageRosterDoesNotCreateAnyCombatPanel()
    {
        var snapshot = Sample();
        Assert.False(CombatHudPolicy.ShowGraph(snapshot, true));
        Assert.Empty(CombatHudPolicy.PartyRows(snapshot, true, true, true));
    }
    [Fact]
    public void UnknownAttributionDoesNotFillThePartyListWithNamesOnly()
    {
        var snapshot = Sample(100, 20);
        Assert.True(CombatHudPolicy.ShowGraph(snapshot, true));
        Assert.Empty(CombatHudPolicy.PartyRows(snapshot, true, true, true));
    }
    [Fact]
    public void CandidatePlayerDamageIsHiddenEvenWhenItIsPositive()
    {
        var snapshot = Sample(100, 0, 80, 0);
        Assert.Empty(CombatHudPolicy.PartyRows(snapshot, true, true, true));
        Assert.Equal(0, CombatHudPolicy.ValidDps(snapshot.Party[0].EstimatedDps));
    }
    [Fact]
    public void MissingDataAndDisabledWidgetsAreHidden()
    {
        var snapshot = Sample(100, 20, 80, 16);
        Assert.Empty(CombatHudPolicy.PartyRows(snapshot, false, true, true));
        Assert.Empty(CombatHudPolicy.PartyRows(snapshot, true, false, true));
        Assert.False(CombatHudPolicy.ShowGraph(snapshot, false));
        Assert.False(CombatHudPolicy.ShowGraph(OverlaySnapshot.Empty("town"), true));
    }
    [Theory]
    [InlineData(double.NaN)] [InlineData(double.PositiveInfinity)] [InlineData(-1)]
    public void InvalidDpsNeverBecomesAVisibleZero(double invalid)
    {
        Assert.Null(CombatHudPolicy.ValidDps(invalid));
        Assert.False(CombatHudPolicy.ShowGraph(Sample(100, invalid), true));
        Assert.Empty(CombatHudPolicy.PartyRows(Sample(100, 20, null, invalid), true, true, true));
    }
    [Fact]
    public void DetailedModeIsAnExplicitOptionForTheFullRoster()
    {
        var member = Assert.Single(CombatHudPolicy.PartyRows(Sample(100, 20, 80, 16), true, true, false));
        Assert.Null(member.AttributedLoss); Assert.Null(member.EstimatedDps);
        Assert.Empty(CombatHudPolicy.PartyRows(Sample(), true, true, true));
    }
}
