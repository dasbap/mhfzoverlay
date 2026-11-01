using MHFZ_Overlay.Services.Memory;
using Xunit;

namespace RainOverlay.Tests;

public class LocalActorReaderTests
{
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void ReadsTheNativeLocalSlotWithoutRemappingIt(int local)
        => Assert.Equal(local, Read(local, false));

    [Fact]
    public void ContextChangingDuringReadCannotRelaxMultiplayerEvidence()
        => Assert.Null(Read(2, true));

    private static int? Read(int local, bool change)
    {
        const long engine = 0x10000000, context = 0x40000000;
        int roots = 0;
        return RainLocalActorReader.Read((address, size) =>
        {
            if (address == engine + 0xE7FFF3C)
                return BitConverter.GetBytes((uint)(context + (change && ++roots > 1 ? 0x1000 : 0)));
            if (address == context + 0x23F8) return new[] { (byte)local };
            if (address == engine + 0xDC6B750 + local * 0x1050L)
            {
                var header = new byte[size]; header[0] = 1;
                BitConverter.GetBytes((ushort)local).CopyTo(header, 12); return header;
            }
            return null;
        }, engine);
    }
}
