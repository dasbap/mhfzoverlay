using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;
public class MonsterNameCatalogTests
{
    [Theory]
    [InlineData(1, "Rathian")]
    [InlineData(65, "Teostra")]
    [InlineData(94, "Dyuragaua")]
    [InlineData(95, "Doragyurosu")]
    [InlineData(106, "Odibatorasu")]
    [InlineData(141, "Toridcless")]
    [InlineData(142, "Gasurabazura")]
    [InlineData(149, "Berserk Raviente")]
    public void ResolvesVerifiedSourceEntries(int id, string expected)
        => Assert.Equal(expected, MonsterNameCatalog.Find(id));

    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(256)]
    [InlineData(133)] [InlineData(136)] [InlineData(156)] [InlineData(118)]
    public void MissingNamesAndPlaceholdersDoNotBecomeMonsterNames(int id)
        => Assert.Null(MonsterNameCatalog.Find(id));

    [Theory]
    [InlineData(89)] [InlineData(113)] [InlineData(146)]
    [InlineData(154)] [InlineData(155)] [InlineData(166)]
    public void DoesNotGuessRankDependentVariants(int id)
    {
        Assert.Null(MonsterNameCatalog.Find(id));
        Assert.Equal($"Monstre {id}", MonsterNameCatalog.Display(id));
    }
    [Fact]
    public void UnknownProperNameIsNotConfusedWithUnknownData()
        => Assert.Equal("UNKNOWN", MonsterNameCatalog.Find(100));
}
