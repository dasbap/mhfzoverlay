namespace MHFZ_Overlay.MemoryTests;

using System;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class LoadedMonsterTests
{
    [Theory]
    [InlineData(0, 1, 149)]
    [InlineData(1, 1, 149)]
    [InlineData(2, 1, 149)]
    [InlineData(3, 1, 149)]
    [InlineData(0, 0, 0)]
    public void ReadsTheLoadedSpeciesWithoutDependingOnTheLegacyQuestTable(int slot, byte type, int expected)
    {
        const long engine = 0x10000000, root = 0xE37DD38, pool = 0x30000000;
        long entity = pool + slot * 0xEF0;
        var header = new byte[0x12];
        header[0] = 1;
        header[3] = 149;
        header[0x10] = type;
        BitConverter.GetBytes((ushort)slot).CopyTo(header, 12);
        byte[]? Read(long address, int length)
        {
            if (address == engine + root && length == 4) return BitConverter.GetBytes((uint)entity);
            if (address >= entity && address + length <= entity + header.Length)
                return header.AsSpan((int)(address - entity), length).ToArray();
            // No legacy table read is needed, even if its four entries are zero.
            if (address == engine + 0x1BEF3D9 && length == 4) return new byte[4];
            return null;
        }
        Assert.Equal(expected, RainLoadedMonsterReader.ReadId(Read, engine, root, slot));
    }
}
