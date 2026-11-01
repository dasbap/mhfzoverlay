namespace MHFZ_Overlay.MemoryTests;

using System;
using System.Linq;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class TonfaBlastTests
{
    private static RainTonfaBlastReader.Sample State(bool consumed = false)
    {
        var stacks = new ushort[9]; stacks[1] = consumed ? (ushort)0 : (ushort)552;
        var counts = new byte[9]; counts[1] = consumed ? (byte)1 : (byte)0;
        return new(10080, 0.36f, new short[] { 0, 1, 1, 1, 1, 1, 1, 7, -1 },
            new float[] { 0.02f, 0.002f, 0, 0, 0, 0, 0, 0.05f, 0 },
            stacks, counts, new short[8], false, consumed);
    }

    [Fact]
    public void AliasedPartsUseNativePerPartRoundingRatherThanRoundingTheTotal()
    {
        var tracker = new ObservedTonfaBlast();
        tracker.Observe(1, 1000, State(), 0);
        // Six physical parts map to logical part one: floor(20*.36)*6 = 42.
        Assert.True(tracker.Observe(1, 958, State(true), 30).Confirmed);
        Assert.False(tracker.Observe(1, 958, State(true), 60).Confirmed);
    }

    [Fact]
    public void DelayedHpApplicationIsConfirmedOnlyOnce()
    {
        var tracker = new ObservedTonfaBlast();
        tracker.Observe(1, 1000, State(), 0);
        var pending = State(true) with { PendingDamage = new short[] { 0, 20, 20, 20, 20, 20, 20, 0 } };
        Assert.False(tracker.Observe(1, 1000, pending, 20).Confirmed);
        var result = tracker.Observe(1, 958, State(true), 40);
        Assert.True(result.Confirmed);
        Assert.Equal(40L, result.DamageMilliseconds);
        Assert.False(tracker.Observe(1, 958, State(true), 60).Confirmed);
    }

    [Theory]
    [InlineData(41)]
    [InlineData(43)]
    [InlineData(142)]
    public void AMixedOrDifferentHpLossIsNotRelabeledAsTonfa(int loss)
    {
        var tracker = new ObservedTonfaBlast();
        tracker.Observe(1, 1000, State(), 0);
        Assert.False(tracker.Observe(1, 1000 - loss, State(true), 30).Confirmed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OtherDamageOrAnActiveAttackDescriptorRejectsTheWholeBatch(bool extraDamage)
    {
        var tracker = new ObservedTonfaBlast();
        tracker.Observe(1, 1000, State(), 0);
        var after = extraDamage ? State(true) with { OtherDamage = true }
            : State(true) with { DescriptorCleared = false };
        Assert.False(tracker.Observe(1, 958, after, 30).Confirmed);
    }

    [Fact]
    public void GapsFailedReadsAndEntityChangesDoNotInventAnExplosion()
    {
        var tracker = new ObservedTonfaBlast();
        tracker.Observe(1, 1000, State(), 0);
        Assert.False(tracker.Observe(1, 958, State(true), 150).Confirmed);
        tracker.Reset();
        tracker.Observe(1, 1000, State(), 0);
        tracker.Observe(1, 1000, null, 10);
        Assert.False(tracker.Observe(1, 958, State(true), 30).Confirmed);
        tracker.Reset();
        tracker.Observe(1, 1000, State(), 0);
        Assert.False(tracker.Observe(2, 958, State(true), 30).Confirmed);
    }

    [Fact]
    public void StackClearingWithoutTheNativeExplosionCounterIsInsufficient()
    {
        var tracker = new ObservedTonfaBlast();
        tracker.Observe(1, 1000, State(), 0);
        Assert.False(tracker.Observe(1, 958, State(true) with { Explosions = new byte[9] }, 30).Confirmed);
    }

    [Fact]
    public void PreexistingOrMixedPendingDamageIsNotCreditedToTheExplosion()
    {
        var tracker = new ObservedTonfaBlast();
        tracker.Observe(1, 1000, State() with { PendingDamage = new short[] { 5, 0, 0, 0, 0, 0, 0, 0 } }, 0);
        Assert.False(tracker.Observe(1, 958, State(true), 30).Confirmed);
        tracker.Reset();
        tracker.Observe(1, 1000, State(), 0);
        Assert.False(tracker.Observe(1, 958, State(true) with { PendingDamage = new short[] { 9, 20, 20, 20, 20, 20, 20, 0 } }, 30).Confirmed);
    }

    [Fact]
    public void ChangedDefenseAndRepeatedEventsWhilePendingRemainUnknown()
    {
        var tracker = new ObservedTonfaBlast();
        tracker.Observe(1, 1000, State(), 0);
        tracker.Observe(1, 1000, State(true), 20);
        Assert.False(tracker.Observe(1, 958, State(true) with { Defense = 0.4f }, 40).Confirmed);
    }

    [Fact]
    public void ConfirmedExplosionGoesToTeamEffectsEvenWithCappedPlayerCounters()
    {
        var blast = new ObservedTonfaBlast();
        blast.Observe(1, 1000, State(), 0);
        var evidence = blast.Observe(1, 958, State(true), 40);
        var tracker = new ObservedHealthDamageTracker();
        var counters = Enumerable.Repeat((ushort)32767, 4).ToArray();
        tracker.Observe(1, 151, 1000, null, counters, 0, true);
        tracker.Observe(1, 151, 1000, null, counters, 30, true);
        tracker.Observe(1, 151, 958, 0, counters, 40, true,
            confirmedTeamEffect: evidence.Confirmed, confirmedTeamEffectAt: evidence.DamageMilliseconds);
        tracker.Observe(1, 151, 958, null, counters, 70, true);
        Assert.Equal(42, tracker.TeamEffectDamage);
        Assert.Equal(42, tracker.OverallDamage);
        Assert.Equal(0, tracker.UnassignedDamage);
        Assert.All(tracker.Damage, value => Assert.Equal(0, value));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReaderDecodesNativeMaximumAndRejectsTornConsumption(bool torn)
    {
        const long engine = 0x10000000, entity = 0x30000000, config = 0x31000000;
        const uint mapAddress = 0x32000000, scaleAddress = 0x33000000;
        const ushort key = 1234, salt = 2345;
        var state = new byte[0xEF0]; state[0] = 1; state[3] = 151; state[0x10] = 1;
        ushort masked = unchecked((ushort)(10080 ^ ~key ^ salt ^ (ushort)((engine + 0x2D5EC0) & 65535)));
        ushort encoded = (ushort)((masked << 3) | (masked >> 13));
        BitConverter.GetBytes(encoded).CopyTo(state, 0x6BC);
        BitConverter.GetBytes(0.36f).CopyTo(state, 0x89C);
        var reference = State();
        byte[] map = reference.PartMap.SelectMany(BitConverter.GetBytes).ToArray();
        byte[] scales = reference.Scales.SelectMany(BitConverter.GetBytes).ToArray();
        int snapshots = 0;
        byte[]? Read(long address, int length)
        {
            if (address == entity && length == state.Length)
            {
                var copy = (byte[])state.Clone();
                if (torn && ++snapshots > 1) copy[0xD2B] = 1;
                return copy;
            }
            if (address == engine + 0xEDB768E) return BitConverter.GetBytes(key);
            if (address == engine + 0x1A422C4) return BitConverter.GetBytes(salt);
            if (address == engine + 0xE77DCE0) return BitConverter.GetBytes((uint)config);
            if (address == config + 0x2C) return BitConverter.GetBytes(mapAddress).Concat(BitConverter.GetBytes(scaleAddress)).ToArray();
            if (address == mapAddress + 151 * 18L) return map;
            if (address == scaleAddress + 151 * 36L) return scales;
            if (address == engine + 0xE800188 + 0x4E) return new byte[16];
            return null;
        }
        var sample = RainTonfaBlastReader.Read(Read, engine, entity);
        if (torn) Assert.Null(sample);
        else Assert.Equal(10080, sample!.MaximumHealth);
    }
}
