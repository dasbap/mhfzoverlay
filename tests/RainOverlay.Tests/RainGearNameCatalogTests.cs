using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class RainGearNameCatalogTests
{
    [Theory]
    [InlineData("head", 0x372C, "Casquette Rocras ZP")]
    [InlineData("head", 0x3527, "Goruganosu Head Z")]
    [InlineData("waist", 0x3527, "Manteau Alisha ZP")]
    public void RainArmorIdsResolveBySlot(string slot, int id, string expected)
    {
        Assert.Equal(expected, RainGearNameCatalog.Find(slot, id));
    }

    [Fact]
    public void SameNumericIdUsesTheRequestedArmorTable()
    {
        Assert.NotEqual(RainGearNameCatalog.Find("head", 0x3527), RainGearNameCatalog.Find("waist", 0x3527));
    }

    [Fact]
    public void InvalidAndUnknownSlotsDoNotProduceNames()
    {
        Assert.Null(RainGearNameCatalog.Find("head", 0));
        Assert.Null(RainGearNameCatalog.Find("weapon", 0x372C));
        Assert.Null(RainGearNameCatalog.Find("head", -1));
    }
}
