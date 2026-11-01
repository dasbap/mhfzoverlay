namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Linq;

/// <summary>Native stack-consumption evidence; does not infer a player owner.</summary>
public static class RainTonfaBlastReader
{
    public sealed record Sample(int MaximumHealth, float Defense, short[] PartMap, float[] Scales,
        ushort[] Stacks, byte[] Explosions, short[] PendingDamage, bool OtherDamage, bool DescriptorCleared);

    public static Sample? Read(Func<long, int, byte[]?> read, long engine, long entity)
    {
        if (!MemoryReadGuard.IsValidRange(entity, 0xEF0) || !MemoryReadGuard.IsValidRange(engine, 1)) return null;
        var rawRead = read;
        read = (address, length) => MemoryReadGuard.Read(rawRead, address, length);
        var state = read(entity, 0xEF0);
        if (state == null || state[0] != 1 || state[0x10] != 1) return null;
        int slot = BitConverter.ToUInt16(state, 12);
        if (slot > 3) return null;
        long keyAddress = engine + 0xEDB768E - slot * 2L;
        var key = read(keyAddress, 2);
        var salt = read(engine + 0x1A422C4, 2);
        var root = read(engine + 0xE77DCE0, 4);
        if (key == null || salt == null || root == null) return null;
        uint config = BitConverter.ToUInt32(root, 0);
        if (config < 0x10000) return null;
        var tables = read(config + 0x2CL, 8);
        if (tables == null) return null;
        uint mapAddress = BitConverter.ToUInt32(tables, 0), scaleAddress = BitConverter.ToUInt32(tables, 4);
        if (mapAddress < 0x10000 || scaleAddress < 0x10000) return null;
        int species = state[3];
        var mapBytes = read(mapAddress + species * 18L, 18);
        var scaleBytes = read(scaleAddress + species * 36L, 36);
        uint extraPointer = BitConverter.ToUInt32(state, 0xD80);
        long extraAddress = extraPointer >= 0x10000 ? extraPointer : engine + 0xE800188;
        var extra = read(extraAddress + 0x4E, 16);
        if (mapBytes == null || scaleBytes == null || extra == null) return null;
        var after = read(entity, 0xEF0);
        if (after == null || !Same(state, after, 0, 0x12) || !Same(state, after, 0x6BC, 2)
            || !Same(state, after, 0x84C, 0x80) || !Same(state, after, 0xCF2, 0x64)
            || !Same(state, after, 0xD80, 4)
            || !EqualsBytes(key, read(keyAddress, 2))
            || !EqualsBytes(salt, read(engine + 0x1A422C4, 2))
            || !EqualsBytes(root, read(engine + 0xE77DCE0, 4))
            || !EqualsBytes(tables, read(config + 0x2CL, 8))
            || !EqualsBytes(mapBytes, read(mapAddress + species * 18L, 18))
            || !EqualsBytes(scaleBytes, read(scaleAddress + species * 36L, 36))
            || !EqualsBytes(extra, read(extraAddress + 0x4E, 16))) return null;
        ushort encoded = BitConverter.ToUInt16(state, 0x6BC);
        int maximum = (ushort)(((encoded << 13) | (encoded >> 3))
            ^ ~BitConverter.ToUInt16(key, 0) ^ BitConverter.ToUInt16(salt, 0)
            ^ (ushort)((engine + 0x2D5EC0) & 65535));
        float defense = BitConverter.ToSingle(state, 0x89C);
        if (maximum <= 0 || maximum > short.MaxValue || !float.IsFinite(defense)
            || defense <= 0 || defense > 100) return null;
        return new Sample(maximum, defense,
            Enumerable.Range(0, 9).Select(i => BitConverter.ToInt16(mapBytes, i * 2)).ToArray(),
            Enumerable.Range(0, 9).Select(i => BitConverter.ToSingle(scaleBytes, i * 4)).ToArray(),
            Enumerable.Range(0, 9).Select(i => BitConverter.ToUInt16(state, 0xCF2 + i * 2)).ToArray(),
            state.AsSpan(0xD2A, 9).ToArray(),
            Enumerable.Range(0, 8).Select(i => BitConverter.ToInt16(state, 0x854 + i * 2)).ToArray(),
            state[0x892] == 1 || BitConverter.ToInt16(state, 0xD54) != 0 || extra.Any(b => b != 0),
            BitConverter.ToUInt32(state, 0x8C8) == 0);
    }

    private static bool Same(byte[] first, byte[] second, int offset, int count)
        => first.AsSpan(offset, count).SequenceEqual(second.AsSpan(offset, count));

    private static bool EqualsBytes(byte[] first, byte[]? second)
        => second != null && first.AsSpan().SequenceEqual(second);
}
