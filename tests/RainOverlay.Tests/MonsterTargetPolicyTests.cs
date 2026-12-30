using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class MonsterTargetPolicyTests
{
    [Theory]
    [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(10)] [InlineData(19)]
    [InlineData(66)] [InlineData(73)] [InlineData(97)] [InlineData(98)]
    [InlineData(88)] [InlineData(102)] [InlineData(117)] [InlineData(124)] [InlineData(143)]
    public void HidesKnownNonTargetEntities(int id) => Assert.False(MonsterTargetPolicy.IsDisplayable(id));

    [Theory]
    [InlineData(1)] [InlineData(14)] [InlineData(68)] [InlineData(80)]
    [InlineData(94)] [InlineData(139)] [InlineData(159)] [InlineData(162)]
    [InlineData(165)] [InlineData(176)] [InlineData(250)]
    public void KeepsLargeAndUnknownSpeciesVisible(int id) => Assert.True(MonsterTargetPolicy.IsDisplayable(id));

    [Theory]
    [InlineData(0)] [InlineData(-1)]
    public void RejectsEmptyOrInvalidIds(int id) => Assert.False(MonsterTargetPolicy.IsDisplayable(id));
}
