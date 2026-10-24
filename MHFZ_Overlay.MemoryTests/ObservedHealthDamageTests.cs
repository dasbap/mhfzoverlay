namespace MHFZ_Overlay.MemoryTests;

using System;
using System.Collections.Generic;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class ObservedHealthDamageTests
{
    private static readonly ushort[] Zero = new ushort[4];

    [Fact]
    public void HealthLossContinuesAfterBothContributionCountersCap()
    {
        var tracker = new ObservedHealthDamageTracker();
        ushort[] capped = { 0, 32767, 32767, 0 };
        tracker.Observe(1, 170, 30000, null, capped, 0);
        tracker.Observe(1, 170, 30000, null, capped, 30);
        tracker.Observe(1, 170, 29000, 1, capped, 40);
        tracker.Observe(1, 170, 28500, 2, capped, 60);
        tracker.Observe(1, 170, 28500, 2, capped, 95);
        Assert.Equal(new long[] { 0, 1000, 500, 0 }, tracker.Damage);
        Assert.Equal(50, tracker.Dps(1, 20));
        Assert.Equal(25, tracker.Dps(1, 40));
        Assert.True(tracker.PartialHistory);
    }

    [Fact]
    public void KeepsTheSourceAtTheHealthChangeInsteadOfTheLaterLastAttacker()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 170, 30000, null, Zero, 0);
        tracker.Observe(1, 170, 30000, null, Zero, 30);
        tracker.Observe(1, 170, 29948, 2, new ushort[] { 0, 0, 164, 0 }, 40);
        tracker.Observe(1, 170, 29948, 1, new ushort[] { 0, 0, 164, 0 }, 75);
        Assert.Equal(52, tracker.Damage[2]);
        Assert.Equal(0, tracker.Damage[1]);
    }

    [Fact]
    public void PlayerHitsAndUnknownSpecialDamageAreNotAssignedToBots()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 170, 30000, null, Zero, 0);
        tracker.Observe(1, 170, 30000, null, Zero, 30);
        tracker.Observe(1, 170, 29949, 0, Zero, 40);
        tracker.Observe(1, 170, 29949, 0, Zero, 75);
        tracker.Observe(1, 170, 29661, null, Zero, 90);
        tracker.Observe(1, 170, 29661, null, Zero, 125);
        Assert.Equal(51, tracker.Damage[0]);
        Assert.Equal(0, tracker.Damage[1] + tracker.Damage[2] + tracker.Damage[3]);
        Assert.Equal(288, tracker.UnassignedDamage);
    }

    [Fact]
    public void RejectsTransientRekeyingDropAndDoesNotCountItsRecoveryAgain()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 170, 30000, null, Zero, 0);
        tracker.Observe(1, 170, 30000, null, Zero, 30);
        tracker.Observe(1, 170, 25, 1, Zero, 40);
        tracker.Observe(1, 170, 29950, 2, Zero, 55);
        tracker.Observe(1, 170, 29950, 2, Zero, 90);
        Assert.Equal(0, tracker.Damage[1]);
        Assert.Equal(50, tracker.Damage[2]);
        Assert.Equal(0, tracker.UnassignedDamage);
    }

    [Fact]
    public void RejectsTransientHighDecodeInsteadOfCountingItsRecoveryAsDamage()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 170, 30000, null, Zero, 0);
        tracker.Observe(1, 170, 30000, null, Zero, 30);
        tracker.Observe(1, 170, 58000, 1, Zero, 40);
        tracker.Observe(1, 170, 29950, 2, Zero, 55);
        tracker.Observe(1, 170, 29950, 2, Zero, 90);
        Assert.Equal(0, tracker.Damage[1]);
        Assert.Equal(50, tracker.Damage[2]);
        Assert.Equal(0, tracker.UnassignedDamage);
    }

    [Fact]
    public void SimultaneousContributorsAndLongSamplingGapsRemainUnassigned()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 170, 30000, null, Zero, 0);
        tracker.Observe(1, 170, 30000, null, Zero, 30);
        tracker.Observe(1, 170, 30000, 1, new ushort[] { 0, 100, 0, 0 }, 40);
        tracker.Observe(1, 170, 29920, 2, new ushort[] { 0, 100, 150, 0 }, 55);
        tracker.Observe(1, 170, 29920, 2, new ushort[] { 0, 100, 150, 0 }, 90);
        tracker.Observe(1, 170, 29820, 1, new ushort[] { 0, 100, 150, 0 }, 300);
        tracker.Observe(1, 170, 29820, 1, new ushort[] { 0, 100, 150, 0 }, 335);
        Assert.Equal(180, tracker.UnassignedDamage);
        Assert.Equal(0, tracker.Damage[1] + tracker.Damage[2]);
        Assert.True(tracker.PartialHistory);
    }

    [Fact]
    public void RoadFloorsAndNewQuestsDoNotInventDamageFromReusedActors()
    {
        var tracker = new ObservedHealthDamageTracker();
        tracker.Observe(1, 170, 30000, null, Zero, 0);
        tracker.Observe(1, 170, 30000, null, Zero, 30);
        tracker.Observe(1, 170, 29000, 1, Zero, 40);
        tracker.Observe(1, 170, 29000, 1, Zero, 75);
        tracker.NewEncounter();
        tracker.Observe(1, 170, 8400, null, Zero, 80);
        tracker.Observe(1, 170, 8400, null, Zero, 115);
        Assert.Equal(1000, tracker.Damage[1]);
        tracker.Reset();
        Assert.Equal(0, tracker.Damage[1]);
        Assert.Equal(0, tracker.UnassignedDamage);
        Assert.False(tracker.PartialHistory);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, null)]
    public void ReaderDoesNotAttributeRecycledDescriptors(bool recycled, int? expectedActor)
    {
        const long engine = 0x10000000, entity = 0x30000000, descriptor = 0x1EC9E15C;
        long owner = engine + 0xDC6B750 + 0x1050;
        var header = new byte[0x12]; header[0] = 1; header[12] = 1;
        var state = new byte[0x80]; BitConverter.GetBytes((uint)descriptor).CopyTo(state, 0x7C);
        ushort salt = 7, key = 11, hp = 30000;
        ushort decodedXor = (ushort)(hp ^ (ushort)~key ^ salt ^ 0x5EC0);
        ushort encoded = (ushort)((decodedXor << 5) | (decodedXor >> 11));
        var fields = new Dictionary<long, byte[]>
        {
            [engine + 0xE37DD38] = BitConverter.GetBytes((uint)entity),
            [entity] = new byte[] { 1, 1 }, [entity + 12] = new byte[] { 0, 0 },
            [engine + 0xEDB768E] = BitConverter.GetBytes(key),
            [engine + 0x1A422C4] = BitConverter.GetBytes(salt),
            [entity + 0x624] = BitConverter.GetBytes(encoded),
            [entity + 0x84C] = state,
            [entity + 0x8C8] = BitConverter.GetBytes((uint)descriptor),
            [entity + 0xCDE] = new byte[8],
            [owner] = header,
        };
        int ownerReads = 0;
        byte[]? Read(long address, int count)
        {
            if (address == descriptor + 0xAC)
                return BitConverter.GetBytes((uint)(owner + (recycled && ++ownerReads > 1 ? 0x1050 : 0)));
            return fields.TryGetValue(address, out var bytes) ? bytes : null;
        }
        var sample = RainHealthDamageReader.Read(Read, engine, 0xE37DD38, 0);
        Assert.NotNull(sample);
        Assert.Equal(30000, sample!.Health);
        Assert.Equal(expectedActor, sample.Actor);
    }
}
