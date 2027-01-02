using MHFZ_Overlay.Services.Memory;

namespace RainOverlay.Core;

// Guarded historical part-counter layout; names are resolved separately by species.
public static class MonsterPartHealthReader
{
    public sealed record Sample(int Slot, int Species, long Entity, int? MonsterHealth, ushort[] RawWords, byte[] RawBlock);
    private sealed record Context(ushort Quest, ushort Area, byte Road, ushort Floor);

    public static Sample? Read(Func<long, int, byte[]?> read, long engine, int slot,
        Func<Func<long, int, byte[]?>, long, bool>? validate = null)
    {
        if (!(validate ?? MemoryModuleResolver.IsKnownHgeEngine)(read, engine)) return null;
        return ReadKnownEngine(read, engine, slot);
    }

    // Kept internal for simulated tests; the live entry point always validates signatures.
    internal static Sample? ReadKnownEngine(Func<long, int, byte[]?> rawRead, long engine, int slot)
    {
        if (slot is < 0 or > 3) return null;
        byte[]? Read(long a, int n) => MemoryReadGuard.Read(rawRead, a, n);
        Context? ReadContext()
        {
            var quest = Read(engine + 0xEBEE53C, 2);
            var area = Read(engine + 0xDC6BF48, 2);
            var road = Read(engine + 0xDCD4490, 1);
            if (quest == null || area == null || road == null) return null;
            var floor = road[0] > 0 ? Read(engine + 0xE87FAF0, 2) : new byte[2];
            return floor == null ? null : new Context(BitConverter.ToUInt16(quest),
                BitConverter.ToUInt16(area), road[0], BitConverter.ToUInt16(floor));
        }
        var context = ReadContext();
        if (context == null || context.Quest == 0) return null;
        long root = context.Road > 0 ? 0xE37DF18 : 0xE37DD38;
        var entity = HgeMonsterHealthReader.FindEntity(Read, engine, root, slot);
        if (!entity.HasValue) return null;
        var header = Read(entity.Value, 0x12);
        if (header == null || header[0] != 1 || header[0x10] != 1 || header[3] == 0
            || BitConverter.ToUInt16(header, 12) != slot) return null;
        var block = Read(entity.Value + 0x348, 0x50);
        var health = HgeMonsterHealthReader.Read(Read, engine, root, slot);
        var after = Read(entity.Value + 0x348, 0x50);
        var headerAfter = Read(entity.Value, 0x12);
        if (block == null || after == null || !block.SequenceEqual(after)
            || headerAfter == null || !header.SequenceEqual(headerAfter)
            || HgeMonsterHealthReader.FindEntity(Read, engine, root, slot) != entity
            || ReadContext() != context) return null;
        return new Sample(slot, header[3], entity.Value, health,
            Enumerable.Range(0, 10).Select(i => BitConverter.ToUInt16(block, i * 8)).ToArray(), block);
    }
}
