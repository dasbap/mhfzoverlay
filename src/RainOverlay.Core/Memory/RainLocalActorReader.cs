namespace MHFZ_Overlay.Services.Memory;

/// <summary>Reads the native local slot; does not remap the roster or guess from names.</summary>
public static class RainLocalActorReader
{
    public static int? Read(Func<long, int, byte[]?> rawRead, long engine)
    {
        if (!MemoryReadGuard.IsValidRange(engine, 1)) return null;
        byte[]? Read(long address, int count) => MemoryReadGuard.Read(rawRead, address, count);
        var context = Read(engine + 0xE7FFF3C, 4);
        if (context == null) return null;
        uint pointer = BitConverter.ToUInt32(context);
        if (!MemoryReadGuard.IsValidRange(pointer, 0x23F9)) return null;
        var local = Read(pointer + 0x23F8L, 1);
        if (local == null || local[0] > 3) return null;
        var header = Read(engine + 0xDC6B750 + local[0] * 0x1050L, 0x12);
        var after = Read(engine + 0xE7FFF3C, 4);
        var localAfter = Read(pointer + 0x23F8L, 1);
        var headerAfter = Read(engine + 0xDC6B750 + local[0] * 0x1050L, 0x12);
        return header != null && header[0] == 1 && header[0x10] == 0
            && BitConverter.ToUInt16(header, 12) == local[0] && after != null && context.SequenceEqual(after)
            && localAfter != null && local.SequenceEqual(localAfter)
            && headerAfter != null && header.SequenceEqual(headerAfter) ? local[0] : null;
    }
}
