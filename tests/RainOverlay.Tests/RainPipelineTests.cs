using MHFZ_Overlay.Services.Memory;
using Xunit;

namespace RainOverlay.Tests;

public class RainPipelineTests
{
    [Theory]
    [InlineData(null, false, false, true)]
    [InlineData(0, false, false, false)]
    [InlineData(0, true, false, true)]
    [InlineData(0, false, true, true)]
    [InlineData(2, false, false, false)]
    [InlineData(2, true, false, true)]
    public void SoloCompanionsAndHumanMultiplayerKeepDistinctEvidenceRules(int? local, bool remoteHuman, bool gap, bool strict)
    {
        var members = Enumerable.Range(0, 4).Select(i => new RainPartyReader.Member(i, $"slot{i}",
            i == (local ?? 0) || remoteHuman && i == ((local ?? 0) + 1) % 4, null)).ToArray();
        Assert.Equal(strict, RainAttributionPolicy.NeedsFreshCounters(members, local, gap));
        if (local.HasValue)
        {
            RainPartyReader.Member?[] missing = members;
            missing[local.Value] = null;
            Assert.True(RainAttributionPolicy.NeedsFreshCounters(missing, local, false));
        }
    }

    [Fact]
    public void ForgettingOneMonsterDoesNotEraseTheOtherMonstersPendingBaseline()
    {
        var tracker = new ObservedHealthDamageTracker();
        var counters = new ushort[4];
        tracker.Observe(1, 21, 1000, null, counters, 0);
        tracker.Observe(2, 22, 1000, null, counters, 0);
        tracker.Observe(1, 21, 1000, null, counters, 30);
        tracker.Observe(2, 22, 1000, null, counters, 30);
        tracker.ForgetEncounter(1, 21);
        tracker.Observe(2, 22, 900, null, counters, 40);
        tracker.Observe(2, 22, 900, null, counters, 70);
        Assert.Equal(100, tracker.OverallDamage);
        Assert.Equal(100, tracker.UnassignedDamage);
    }

    [Theory]
    [InlineData(0)] [InlineData(long.MaxValue)]
    public void EffectReadersRejectInvalidEntitiesBeforeReading(long entity)
    {
        byte[]? Forbidden(long address, int size) => throw new Exception("Unexpected read");
        Assert.Null(RainIceAgeDamageReader.Read(Forbidden, 0x10000000, entity));
        Assert.Null(RainTonfaBlastReader.Read(Forbidden, 0x10000000, entity));
    }

    [Fact]
    public void EffectAndLocalReadersRejectPartialMemory()
    {
        byte[]? Partial(long address, int size) => new byte[size - 1];
        Assert.Null(RainIceAgeDamageReader.Read(Partial, 0x10000000, 0x30000000));
        Assert.Null(RainTonfaBlastReader.Read(Partial, 0x10000000, 0x30000000));
        Assert.Null(RainLocalActorReader.Read(Partial, 0x10000000));
    }
}
