namespace MHFZ_Overlay.MemoryTests;

using System;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class JapanesePartyNameTests
{
    [Theory]
    // Actual CP932 name bytes observed in the 2026-10-27 multiplayer capture.
    [InlineData("82D082C882C182BF", "\u3072\u306a\u3063\u3061")]
    [InlineData("8E588CE8", "\u73ca\u745a")]
    [InlineData("E381B2E381AAE381A3E381A1", "\u3072\u306a\u3063\u3061")]
    public void JapaneseNamesKeepHumanPlayersInTheCombatRoster(string hex, string expected)
    {
        var member = ReadMember(Convert.FromHexString(hex));
        Assert.NotNull(member);
        Assert.Equal(expected, member!.Name);
        Assert.True(member.Human);
        Assert.Equal(1, member.NativeActor);
    }

    [Theory]
    [InlineData(0x81)] // Truncated Shift-JIS lead byte.
    [InlineData(0)]    // Empty name during a roster refresh.
    [InlineData(0xFF)] // CP932 private-use byte, not a display name.
    public void UnreadableDisplayNameDoesNotDiscardAnOtherwiseValidatedHuman(byte value)
    {
        var member = ReadMember(new[] { value });
        Assert.NotNull(member);
        Assert.Equal("Emplacement 2 (nom indisponible)", member!.Name);
        Assert.True(member.Human);
    }

    private static RainPartyReader.Member? ReadMember(byte[] name)
    {
        const long engine = 0x10000000;
        const long pointer = engine + 0xDC6B750 + 0x1050;
        byte[]? Read(long address, int count)
        {
            if (address == pointer)
            {
                var header = new byte[0x12];
                header[0] = 1;
                header[12] = 1;
                return header;
            }
            if (address == pointer + 0xB7C)
            {
                var bytes = new byte[32];
                name.CopyTo(bytes, 0);
                return bytes;
            }
            if (address == engine + 0xE6CCC20 + 2 || address == pointer + 0xD05 || address == pointer + 0x411)
                return new byte[1];
            return null;
        }
        return RainPartyReader.Read(Read, engine, 1);
    }
}

