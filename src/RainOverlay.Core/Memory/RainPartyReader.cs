namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Linq;

/// <summary>Read-only combat roster. Logical slot zero always represents the local player.</summary>
public static class RainPartyReader
{
    public sealed record Member(int NativeActor, string Name, bool Human, float[]? Resistances);

    // Swap the two slots rather than aliasing both native zero and the local actor.
    public static int LogicalActor(int native, int local) => native == local ? 0 : native == 0 ? local : native;

    public static ushort[] LogicalCounters(ushort[] native, int local)
    {
        var result = (ushort[])native.Clone();
        if (local >= 0 && local < result.Length)
            (result[0], result[local]) = (result[local], result[0]);
        return result;
    }

    public static Member? Read(Func<long, int, byte[]?> read, long engine, int actor)
    {
        var rawRead = read;
        read = (a, n) => MemoryReadGuard.Read(rawRead, a, n);
        if (actor < 0 || actor > 3) return null;
        long pointer = engine + 0xDC6B750 + actor * 0x1050L;
        var header = read(pointer, 0x12);
        if (header == null || header[0] != 1 || header[0x10] != 0
            || BitConverter.ToUInt16(header, 12) != actor) return null;
        string? name = RainCompanionDamageReader.ReadName(read, engine, actor);
        var roster = read(engine + 0xE6CCC20 + actor * 2L, 1);
        var npc = read(pointer + 0xD05, 1);
        var support = read(pointer + 0x411, 1);
        if (roster == null || npc == null || support == null) return null;
        bool human = (roster[0] & 1) == 0 && npc[0] == 0 && support[0] == 0;
        var defense = read(pointer + 0x7A8, 2);
        var bytes = read(pointer + 0xC10, 20);
        var after = read(pointer + 0xC10, 20);
        float[]? resistance = null;
        if (defense != null && BitConverter.ToUInt16(defense, 0) > 0
            && bytes != null && after != null && bytes.SequenceEqual(after))
        {
            var values = Enumerable.Range(0, 5).Select(i => BitConverter.ToSingle(bytes, i * 4)).ToArray();
            if (values.All(x => float.IsFinite(x) && x >= -1000 && x <= 1000)) resistance = values;
        }
        var headerAfter = read(pointer, 0x12);
        if (headerAfter == null || !header.SequenceEqual(headerAfter)) return null;
        // A display-name decoding failure must not hide a validated combat actor
        // or cause the sampler to discard that actor's damage attribution.
        return new Member(actor, name ?? $"Emplacement {actor + 1} (nom indisponible)", human, resistance);
    }
}


