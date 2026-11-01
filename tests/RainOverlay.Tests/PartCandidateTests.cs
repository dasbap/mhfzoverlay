using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class PartCandidateTests
{
    [Fact]
    public void UnknownSignatureNeverReadsGameplay()
    {
        var addresses = new List<long>();
        Assert.Null(MonsterPartHealthReader.Read((a, n) => { addresses.Add(a); return null; }, Fixture.Engine, 0));
        Assert.Equal(new[] { Fixture.Engine }, addresses);
    }

    [Fact]
    public void RawCandidatesRetainZeroAndHighWordsWithoutClaimingHealth()
    {
        var f = new Fixture();
        var sample = MonsterPartHealthReader.ReadKnownEngine(f.Read, Fixture.Engine, 0);
        Assert.NotNull(sample);
        Assert.Equal(21, sample.Species);
        Assert.Equal(10, sample.RawWords.Length);
        Assert.Equal(0, sample.RawWords[0]);
        Assert.Equal(ushort.MaxValue, sample.RawWords[9]);
        Assert.Null(sample.MonsterHealth);
    }

    [Theory]
    [InlineData("partial")]
    [InlineData("unstable")]
    [InlineData("null-pointer")]
    [InlineData("invalid-pointer")]
    [InlineData("changed-header")]
    [InlineData("zone-change")]
    [InlineData("city")]
    public void InvalidOrChangingSamplesStayUnavailable(string mode)
    {
        var f = new Fixture { Mode = mode };
        Assert.Null(MonsterPartHealthReader.ReadKnownEngine(f.Read, Fixture.Engine, 0));
    }

    private sealed class Fixture
    {
        public const long Engine = 0x10000000, Entity = 0x30000000;
        public string Mode = "valid";
        private int blocks;
        public byte[]? Read(long address, int size)
        {
            if (address == Engine + 0xEBEE53C) return BitConverter.GetBytes((ushort)(Mode == "city" ? 0 : 1));
            if (address == Engine + 0xDC6BF48) return BitConverter.GetBytes((ushort)(Mode == "zone-change" && blocks > 1 ? 2 : 1));
            if (address == Engine + 0xDCD4490) return new byte[1];
            if (address == Engine + 0xE37DD38)
                return BitConverter.GetBytes(Mode == "null-pointer" ? 0u : Mode == "invalid-pointer" ? 0xFFFFu : (uint)Entity);
            if (address == Entity && size is 2 or 0x12)
            {
                var header = new byte[size]; header[0] = 1;
                if (size == 0x12) { header[3] = (byte)(Mode == "changed-header" && blocks > 1 ? 22 : 21); header[0x10] = 1; }
                return header;
            }
            if (address == Entity + 12) return new byte[2];
            if (address == Entity + 0x348)
            {
                blocks++;
                var block = new byte[Mode == "partial" ? 79 : 80];
                block[72] = 255; block[73] = 255;
                if (Mode == "unstable" && blocks > 1) block[0] = 1;
                return block;
            }
            return null;
        }
    }
}
