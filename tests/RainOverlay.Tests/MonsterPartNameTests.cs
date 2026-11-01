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
    public void UnavailableReplacedAndUntestedEntitiesDoNotExposeParts()
    {
        var sample = new MonsterPartHealthReader.Sample(0, 21, 0x30000000, 16284, new ushort[10], new byte[80]);
        Assert.Empty(MonsterPartHealth.From(null, 21, sample.Entity));
        Assert.Empty(MonsterPartHealth.From(sample with { MonsterHealth = null }, 21, sample.Entity));
        Assert.Empty(MonsterPartHealth.From(sample, 21, sample.Entity + 0xEF0));
        Assert.Empty(MonsterPartHealth.From(sample with { Species = 22 }, 21, sample.Entity));
        Assert.Empty(MonsterPartHealth.From(sample with { Species = 8 }, 8, sample.Entity));
    }
}
