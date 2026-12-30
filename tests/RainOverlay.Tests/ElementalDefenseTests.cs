using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;
public class ElementalDefenseTests
{
    private static OverlaySnapshot Snapshot(params PartyReading[] party) => new("ok", Array.Empty<MonsterReading>(), party);
    private static PartyReading Member(float[]? values, bool human = true, int slot = 0)
        => new(slot, "Hunter", human, values, null, null);
    [Fact]
    public void ValuesAreMappedInTheReaderOrderWithoutRequiringDamage()
    {
        var row = Assert.Single(ElementalDefenseTable.From(Snapshot(Member(new float[] { 8, 23, 13, 62, 27 }))));
        Assert.Equal((float?)8, row.Fire); Assert.Equal((float?)23, row.Water); Assert.Equal((float?)13, row.Thunder);
        Assert.Equal((float?)62, row.Ice); Assert.Equal((float?)27, row.Dragon); Assert.Equal("Joueur", row.Kind);
    }
    [Fact]
    public void ValidZeroAndNegativeValuesAreNotConfusedWithMissingData()
    {
        var row = Assert.Single(ElementalDefenseTable.From(Snapshot(Member(new float[] { 0, -10, 20, 0, 0 }, false))));
        Assert.Equal((float?)0, row.Fire); Assert.Equal((float?)-10, row.Water); Assert.Equal("Compagnon", row.Kind);
    }
    [Fact]
    public void MissingAndPartialArraysKeepTheMemberVisibleWithBlankValues()
    {
        var rows = ElementalDefenseTable.From(Snapshot(Member(null), Member(new float[4], true, 1)));
        Assert.Equal(2, rows.Length);
        Assert.Null(rows[0].Fire);
        Assert.Null(rows[1].Dragon);
    }
    [Theory]
    [InlineData(float.NaN)] [InlineData(float.PositiveInfinity)] [InlineData(1001)] [InlineData(-1001)]
    public void InvalidResistanceValuesHideOnlyTheInvalidStats(float value)
        => Assert.Null(Assert.Single(ElementalDefenseTable.From(Snapshot(Member(new float[] { 1, 2, value, 4, 5 })))).Thunder);
    [Fact]
    public void ClearedSnapshotRemovesPreviousRowsAndPlayersRemainInSlotOrder()
    {
        var rows = ElementalDefenseTable.From(Snapshot(Member(new float[5], false, 2), Member(new float[5], true, 0)));
        Assert.Equal(new[] { 0, 2 }, rows.Select(r => r.Slot));
        Assert.Empty(ElementalDefenseTable.From(OverlaySnapshot.Empty("loading")));
    }
}
