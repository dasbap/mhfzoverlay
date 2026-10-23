namespace MHFZ_Overlay.MemoryTests;

using System;
using System.Collections.Generic;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class CompanionDamageTests
{
    [Fact]
    public void NamesFollowActorSlotsAndPreserveUtf8Text()
    {
        const long engine = 0x10000000;
        byte[]? Read(long address, int count)
        {
            for (int actor = 1; actor <= 3; actor++)
                if (address == engine + 0xDC6B750 + actor * 0x1050L + 0xB7C)
                {
                    var bytes = new byte[32];
                    System.Text.Encoding.UTF8.GetBytes(new[] { "miss", "Sunny", "Láyla" }[actor - 1]).CopyTo(bytes, 0);
                    return bytes;
                }
            return null;
        }
        Assert.Equal("miss", RainCompanionDamageReader.ReadName(Read, engine, 1));
        Assert.Equal("Sunny", RainCompanionDamageReader.ReadName(Read, engine, 2));
        Assert.Equal("Láyla", RainCompanionDamageReader.ReadName(Read, engine, 3));
        Assert.Null(RainCompanionDamageReader.ReadName(Read, engine, 4));
    }

    [Fact]
    public void InvalidOrUnterminatedNamesFallBackInsteadOfShowingGarbage()
    {
        const long engine = 0x10000000;
        Assert.Null(RainCompanionDamageReader.ReadName((a, n) => null, engine, 1));
        Assert.Null(RainCompanionDamageReader.ReadName((a, n) => new byte[32], engine, 1));
        Assert.Null(RainCompanionDamageReader.ReadName((a, n) => System.Text.Encoding.ASCII.GetBytes(new string('x', 32)), engine, 1));
        Assert.Null(RainCompanionDamageReader.ReadName((a, n) => new byte[] { 0xFF, 0 }, engine, 1));
        Assert.Null(RainCompanionDamageReader.ReadName((a, n) => new byte[] { 65, 10, 0 }, engine, 1));
    }

    [Fact]
    public void DpsUsesTotalObservedDamageAndElapsedQuestTimeWithDefenseAtEachHit()
    {
        var tracker = new CompanionDamageTracker();
        tracker.Observe(0x30000000, 170, 1, 0, .5f);
        tracker.Observe(0x30000000, 170, 1, 100, .5f);
        Assert.Equal(5, tracker.Dps(0, 10)!.Value, 5);
        tracker.Observe(0x30000000, 170, 1, 140, .25f);
        tracker.Observe(0x30000000, 170, 1, 140, .25f);
        Assert.Equal(60, tracker.EstimatedDamage[0], 5);
        Assert.Equal(3, tracker.Dps(0, 20)!.Value, 5);
        Assert.Equal(1.5, tracker.Dps(0, 40)!.Value, 5);
        Assert.False(tracker.HistoricalEstimate);
    }

    [Fact]
    public void ThreeActorsAndMultipleMonstersKeepIndependentTotals()
    {
        var tracker = new CompanionDamageTracker();
        tracker.Observe(0x30000000, 170, 1, 100, .5f);
        tracker.Observe(0x30000000, 170, 2, 40, .5f);
        tracker.Observe(0x30000000, 170, 3, 200, .5f);
        tracker.Observe(0x30000EF0, 14, 1, 60, .5f);
        Assert.Equal(new double[] { 80, 20, 100 }, tracker.EstimatedDamage);
        Assert.True(tracker.HistoricalEstimate);
    }

    [Fact]
    public void SaturationIsUnavailableInsteadOfAnArtificiallyFallingDps()
    {
        var tracker = new CompanionDamageTracker();
        tracker.Observe(0x30000000, 170, 1, 100, .5f);
        tracker.Observe(0x30000000, 170, 1, 32767, .5f);
        Assert.Null(tracker.Dps(0, 20));
        tracker.Observe(0x30000000, 170, 1, 32767, .5f);
        Assert.Null(tracker.Dps(0, 200));
        tracker.Observe(0x30000000, 170, 2, 200, .5f);
        Assert.Equal(5, tracker.Dps(1, 20)!.Value, 5);
        tracker.Reset();
        Assert.False(tracker.Saturated[0]);
        Assert.False(tracker.Seen[0]);
        Assert.False(tracker.HistoricalEstimate);
        tracker.Observe(0x30000000, 170, 1, 20, .5f);
        Assert.Equal(1, tracker.Dps(0, 10)!.Value, 5);
    }

    [Fact]
    public void CounterResetDoesNotSubtractDamageAndInvalidReadsDoNotCreateSamples()
    {
        var tracker = new CompanionDamageTracker();
        tracker.Observe(1, 170, 1, 100, .5f);
        tracker.Observe(1, 170, 1, 10, .5f);
        Assert.Equal(55, tracker.EstimatedDamage[0], 5);
        Assert.True(tracker.CounterReset);
        tracker.Observe(1, 170, 2, 100, float.NaN);
        tracker.Observe(1, 170, 3, 100, 0);
        Assert.False(tracker.Seen[1]);
        Assert.False(tracker.Seen[2]);
        Assert.Null(tracker.Dps(0, 0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReaderRequiresNpcIdentityAndAConsistentCounterSnapshot(bool changing)
    {
        const long engine = 0x10000000, entity = 0x30000000, context = 0x25000000;
        var header = new byte[0x12]; header[0] = 1; header[12] = 1;
        var table = new byte[8]; BitConverter.GetBytes((ushort)100).CopyTo(table, 2);
        var fields = new Dictionary<long, byte[]>
        {
            [engine + 0xE7FFF3C] = BitConverter.GetBytes((uint)context),
            [context + 0x23F8] = new byte[] { 0 },
            [engine + 0xDC6B750 + 0x1050] = header,
            [engine + 0xE6CCC20 + 2] = new byte[] { 1 },
            [engine + 0xE37DD38] = BitConverter.GetBytes((uint)entity),
            [entity] = new byte[] { 1, 1 }, [entity + 12] = new byte[] { 0, 0 },
            [entity + 0x89C] = BitConverter.GetBytes(.5f),
        };
        int tableReads = 0;
        byte[]? Read(long address, int count)
        {
            if (address == entity + 0x84C)
            {
                var value = (byte[])table.Clone();
                if (changing && ++tableReads > 1) value[2]++;
                return value;
            }
            return fields.TryGetValue(address, out var bytes) ? bytes : null;
        }
        Assert.False(RainCompanionDamageReader.IsCompanion(Read, engine, 1, 1));
        var tracker = new CompanionDamageTracker();
        var present = RainCompanionDamageReader.Read(Read, engine, 0xE37DD38, new[] { 170 }, tracker);
        Assert.True(present[0]);
        Assert.Equal(!changing, tracker.Seen[0]);
        Assert.Equal(changing ? 0 : 50, tracker.EstimatedDamage[0]);
        fields[engine + 0xE6CCC20 + 2] = new byte[] { 0 };
        Assert.False(RainCompanionDamageReader.IsCompanion(Read, engine, 1, 0));
    }
}
