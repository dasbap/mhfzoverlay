namespace MHFZ_Overlay.Services.Memory;

using System;

public static class HgeMonsterHealthReader
{
    public static int? Read(Func<long, int, byte[]?> read, long engineBase, long rootOffset, int slot)
    {
        var rawRead = read;
        read = (address, count) => MemoryReadGuard.Read(rawRead, address, count);
        var address = FindEntity(read, engineBase, rootOffset, slot);
        if (address == null) return null;
        long entity = address.Value;
        var key = read(engineBase + 0xEDB768E - slot * 2L, 2);
        var salt = read(engineBase + 0x1A422C4, 2);
        var encoded = read(entity + 0x624, 2);
        if (encoded == null || key == null || salt == null) return null;
        var keyAfter = read(engineBase + 0xEDB768E - slot * 2L, 2);
        var saltAfter = read(engineBase + 0x1A422C4, 2);
        var encodedAfter = read(entity + 0x624, 2);
        if (keyAfter == null || saltAfter == null || encodedAfter == null
            || BitConverter.ToUInt16(key, 0) != BitConverter.ToUInt16(keyAfter, 0)
            || BitConverter.ToUInt16(salt, 0) != BitConverter.ToUInt16(saltAfter, 0)
            || BitConverter.ToUInt16(encoded, 0) != BitConverter.ToUInt16(encodedAfter, 0)) return null;
        return HgeHealthDecoder.Decode(BitConverter.ToUInt16(encoded, 0), BitConverter.ToUInt16(key, 0),
            BitConverter.ToUInt16(salt, 0), (ushort)((engineBase + 0x2D5EC0) & 65535));
    }

    public static long? FindEntity(Func<long, int, byte[]?> read, long engineBase, long rootOffset, int slot)
    {
        if (slot < 0 || slot >= 256 || !MemoryReadGuard.IsValidRange(engineBase, 1)) return null;
        var rawRead = read;
        read = (address, count) => MemoryReadGuard.Read(rawRead, address, count);
        // Engine actor records are 0x50 bytes apart. Their entity pointers can
        // reference small monsters or cleared entities after a zone transition.
        // Use an active anchor, normalize by its entity index, then validate the
        // requested slot. Never decode zero-filled/despawned structures.
        for (int record = 0; record < 16; record++)
        {
            var pointer = read(engineBase + rootOffset + record * 0x50, 4);
            if (pointer == null) continue;
            long anchor = BitConverter.ToUInt32(pointer, 0);
            if (anchor < 0x10000) continue;
            // Player actors use the same active/index fields, but point into the
            // engine's static player structure instead of the heap entity pool.
            if (anchor >= engineBase && anchor < engineBase + MemoryModuleResolver.HgeImageSize) continue;
            var flags = read(anchor, 2);
            var index = read(anchor + 12, 2);
            if (flags == null || flags[0] != 1 || index == null) continue;
            int anchorIndex = BitConverter.ToUInt16(index, 0);
            if (anchorIndex >= 256) continue;
            long entity = anchor + (slot - anchorIndex) * 0xEF0L;
            if (!MemoryReadGuard.IsValidRange(entity, 0x626)) continue;
            if (entity >= engineBase && entity < engineBase + MemoryModuleResolver.HgeImageSize) continue;
            var targetFlags = read(entity, 2);
            var targetIndex = read(entity + 12, 2);
            if (targetFlags != null && targetFlags[0] == 1 && targetIndex != null && BitConverter.ToUInt16(targetIndex, 0) == slot)
                return entity;
        }

        return null;
    }
}
