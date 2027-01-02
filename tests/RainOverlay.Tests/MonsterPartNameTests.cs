using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class MonsterPartNameTests
{
    [Fact]
    public void PlesiothUsesOriginalOrderRatherThanGuessingHeadFromTheFirstCounter()
    {
        var names = Enumerable.Range(0, 10).Select(i => MonsterPartNameCatalog.Find(21, i)).ToArray();
        Assert.Equal(new string?[] { "Body", "L. Fin", "R. Fin", "L. Leg", "R. Leg", "Neck", "Head", "Tail", "Tail Tip", null }, names);
        Assert.Equal("Corps", MonsterPartNameCatalog.French(21, 0));
        Assert.Equal("Tête", MonsterPartNameCatalog.French(21, 6));
    }

    [Theory]
    [InlineData(0, 0)] [InlineData(256, 0)] [InlineData(21, -1)] [InlineData(21, 10)]
    [InlineData(176, 0)] [InlineData(255, 0)]
    public void MissingNamesStayUnavailable(int species, int index)
        => Assert.Null(MonsterPartNameCatalog.Find(species, index));

    [Fact]
    public void TestedSpeciesDisplaysActualWordsAndHidesSentinelsAndUnnamedSlots()
    {
        var sample = new MonsterPartHealthReader.Sample(0, 21, 0x30000000, 16284,
            new ushort[] { 341, 568, 537, 1988, 1008, 529, 6171, 0, 65535, 0 }, new byte[80]);
        var parts = MonsterPartHealth.From(sample, 21, sample.Entity);
        Assert.Equal(8, parts.Length);
        Assert.Equal(new MonsterPartReading(6, "Tête", 6171), parts[6]);
        Assert.Equal(0, parts[7].Current); // A readable zero is not a missing value or proof of a break.
        Assert.Equal(1988, parts[3].Current); // Do not cap at the first observed word (1000).
    }

    [Fact]
    public void UnavailableReplacedAndUnknownEntitiesDoNotExposeParts()
    {
        var sample = new MonsterPartHealthReader.Sample(0, 21, 0x30000000, 16284, new ushort[10], new byte[80]);
        Assert.Empty(MonsterPartHealth.From(null, 21, sample.Entity));
        Assert.Equal(9, MonsterPartHealth.From(sample with { MonsterHealth = null }, 21, sample.Entity).Length);
        Assert.Empty(MonsterPartHealth.From(sample, 21, sample.Entity + 0xEF0));
        Assert.Empty(MonsterPartHealth.From(sample with { Species = 22 }, 21, sample.Entity));
        Assert.Empty(MonsterPartHealth.From(sample with { Species = 255 }, 255, sample.Entity));
    }

    [Theory]
    [InlineData(1, 6, "Head")]
    [InlineData(8, 0, "Body")]
    [InlineData(17, 5, "Head")]
    [InlineData(21, 6, "Head")]
    public void OtherCataloguedSpeciesUseTheirOwnOrder(int species, int index, string sourceName)
    {
        var sample = new MonsterPartHealthReader.Sample(0, species, 0x30000000, 10000,
            Enumerable.Range(0, 10).Select(i => (ushort)(100 + i)).ToArray(), new byte[80]);
        Assert.True(MonsterPartHealth.Supported(species));
        Assert.Equal(sourceName, MonsterPartNameCatalog.Find(species, index));
        var part = Assert.Single(MonsterPartHealth.From(sample, species, sample.Entity).Where(p => p.Index == index));
        Assert.Equal(100 + index, part.Current);
    }
}
