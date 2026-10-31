using System;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class PartyDamageTests
{
    [Theory]
    [InlineData(1, 78)]
    [InlineData(0, 0)]
    public void RoadGuestCanReadLoadedMonsterWithoutChoiceData(byte type, int expected)
    {
        byte[]? Read(long address, int count)
        {
            if (address == 0x1E37DF18) return BitConverter.GetBytes((uint)0x20000000);
            if (address == 0x2000000C) return new byte[2];
            if (address == 0x20000000)
            {
                var header = new byte[count];
                header[0] = 1;
                if (count > 3) header[3] = 78;
                if (count > 0x10) header[0x10] = type;
                return header;
            }
            return null;
        }
        Assert.Equal(expected, RainLoadedMonsterReader.ReadId(Read, 0x10000000, 0xE37DF18, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void LocalPlayerAndRemoteNativeZeroRemainDistinct(int local)
    {
        var nativeCounters = new ushort[] { 10, 20, 30, 40 };
        var counters = RainPartyReader.LogicalCounters(nativeCounters, local);
        var seen = new bool[4];
        for (int native = 0; native < 4; native++)
        {
            int logical = RainPartyReader.LogicalActor(native, local);
            Assert.False(seen[logical]);
            seen[logical] = true;
            Assert.Equal(nativeCounters[native], counters[logical]);
        }
        Assert.Equal(0, RainPartyReader.LogicalActor(local, local));
    }

    [Fact]
    public void PartyNumbersRemainIndependentAndCanExceedCappedCounter()
    {
        var publisher = new PartyDamagePublisher();
        Assert.Equal(40000, publisher.Collect(1, 40000));
        Assert.Equal(300, publisher.Collect(2, 300));
        Assert.Equal(0, publisher.Collect(1, 40000));
        Assert.Equal(125, publisher.Collect(1, 40125));
        Assert.Equal(0, publisher.Collect(0, 999));
        publisher.Reset();
        Assert.Equal(25, publisher.Collect(1, 25));
    }

    [Fact]
    public void MissingNpcClassificationDoesNotBecomeAHuman()
    {
        const long engine = 0x10000000;
        const long actor = engine + 0xDC6B750;
        byte[]? Read(long address, int count)
        {
            if (address == actor && count == 0x12)
            {
                var header = new byte[0x12];
                header[0] = 1;
                return header;
            }
            if (address == actor + 0xB7C)
            {
                var name = new byte[32];
                name[0] = (byte)'N';
                return name;
            }
            return null;
        }
        Assert.Null(RainPartyReader.Read(Read, engine, 0));
    }
}
