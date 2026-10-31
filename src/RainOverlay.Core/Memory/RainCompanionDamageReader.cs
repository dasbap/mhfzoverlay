namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public static class RainCompanionDamageReader
{
    private static readonly Encoding JapaneseEncoding = CodePagesEncodingProvider.Instance.GetEncoding(
        932, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!;

    public static string? ReadName(Func<long, int, byte[]?> read, long engine, int actor)
    {
        var rawRead = read;
        read = (a, n) => MemoryReadGuard.Read(rawRead, a, n);
        if (actor < 0 || actor > 3) return null;
        var bytes = read(engine + 0xDC6B750 + actor * 0x1050L + 0xB7C, 32);
        if (bytes == null) return null;
        int end = Array.IndexOf(bytes, (byte)0);
        if (end <= 0) return null;
        try
        {
            string name;
            try { name = new UTF8Encoding(false, true).GetString(bytes, 0, end); }
            catch (DecoderFallbackException) { name = JapaneseEncoding.GetString(bytes, 0, end); }
            foreach (char character in name)
                if (char.IsControl(character) || char.GetUnicodeCategory(character) == UnicodeCategory.PrivateUse) return null;
            name = name.Trim();
            return name.Length == 0 ? null : name;
        }
        catch (DecoderFallbackException) { return null; }
    }

    public static bool IsCompanion(Func<long, int, byte[]?> read, long engine, int actor, int localActor)
    {
        var rawRead = read;
        read = (a, n) => MemoryReadGuard.Read(rawRead, a, n);
        if (actor < 1 || actor > 3 || actor == localActor) return false;
        long pointer = engine + 0xDC6B750 + actor * 0x1050L;
        var header = read(pointer, 0x12);
        if (header == null || header[0] != 1 || header[0x10] != 0 || BitConverter.ToUInt16(header, 12) != actor) return false;
        var roster = read(engine + 0xE6CCC20 + actor * 2L, 1);
        var companion = read(pointer + 0xD05, 1);
        var support = read(pointer + 0x411, 1);
        return (roster != null && (roster[0] & 1) != 0)
            || (companion != null && companion[0] != 0) || (support != null && support[0] != 0);
    }

    public static bool[] Read(Func<long, int, byte[]?> read, long engine, long root,
        IReadOnlyList<int> monsterIds, CompanionDamageTracker tracker)
    {
        var rawRead = read;
        read = (a, n) => MemoryReadGuard.Read(rawRead, a, n);
        var present = new bool[3];
        var context = read(engine + 0xE7FFF3C, 4);
        if (context == null) return present;
        uint contextAddress = BitConverter.ToUInt32(context, 0);
        var local = read(contextAddress + 0x23F8L, 1);
        if (local == null) return present;
        for (int actor = 1; actor <= 3; actor++) present[actor - 1] = IsCompanion(read, engine, actor, local[0]);
        for (int slot = 0; slot < monsterIds.Count && slot < 4; slot++)
        {
            if (monsterIds[slot] == 0) continue;
            var entity = HgeMonsterHealthReader.FindEntity(read, engine, root, slot);
            if (!entity.HasValue) continue;
            var table = read(entity.Value + 0x84C, 8);
            var defense = read(entity.Value + 0x89C, 4);
            var after = read(entity.Value + 0x84C, 8);
            if (table == null || defense == null || after == null) continue;
            bool coherent = true;
            for (int i = 0; i < 8; i++) if (table[i] != after[i]) coherent = false;
            if (!coherent) continue;
            for (int actor = 1; actor <= 3; actor++)
                if (present[actor - 1]) tracker.Observe(entity.Value, monsterIds[slot], actor,
                    BitConverter.ToUInt16(table, actor * 2), BitConverter.ToSingle(defense, 0));
        }
        return present;
    }
}

