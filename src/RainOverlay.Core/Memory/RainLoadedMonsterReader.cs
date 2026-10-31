namespace MHFZ_Overlay.Services.Memory;

using System;

public static class RainLoadedMonsterReader
{
    public static int ReadId(Func<long, int, byte[]?> read, long engine, long root, int slot)
    {
        var rawRead = read;
        read = (a, n) => MemoryReadGuard.Read(rawRead, a, n);
        long? entity = HgeMonsterHealthReader.FindEntity(read, engine, root, slot);
        if (!entity.HasValue) return 0;
        var header = read(entity.Value, 0x12);
        // Monster entities share the actor header, but have type 1 rather than 0.
        return header != null && header[0] == 1 && header[0x10] == 1
            && BitConverter.ToUInt16(header, 12) == slot ? header[3] : 0;
    }
}

