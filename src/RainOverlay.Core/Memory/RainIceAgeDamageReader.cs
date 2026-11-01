namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Linq;

/// <summary>Reads the deferred HP accumulator and its unique active Ice Age owner.</summary>
public static class RainIceAgeDamageReader
{
    public sealed record Sample(int RawDamage, float Defense, int? NativeActor);

    public static Sample? Read(Func<long, int, byte[]?> read, long engine, long entity)
    {
        if (!MemoryReadGuard.IsValidRange(entity, 0xEF0) || !MemoryReadGuard.IsValidRange(engine, 1)) return null;
        var rawRead = read;
        read = (address, length) => MemoryReadGuard.Read(rawRead, address, length);
        var raw = read(entity + 0xD54, 2);
        var defense = read(entity + 0x89C, 4);
        if (raw == null || defense == null) return null;
        int damage = BitConverter.ToInt16(raw, 0);
        float multiplier = BitConverter.ToSingle(defense, 0);
        if (damage < 0 || !float.IsFinite(multiplier) || multiplier <= 0 || multiplier > 100) return null;
        int? actor = damage > 0 ? UniqueOwner(read, engine, entity) : null;
        var rawAfter = read(entity + 0xD54, 2);
        var defenseAfter = read(entity + 0x89C, 4);
        if (rawAfter == null || defenseAfter == null || !raw.SequenceEqual(rawAfter)
            || !defense.SequenceEqual(defenseAfter)) return null;
        return new Sample(damage, multiplier, actor);
    }

    private static int? UniqueOwner(Func<long, int, byte[]?> read, long engine, long entity)
    {
        var zone = read(entity + 0x7F8, 2);
        var contextBytes = read(engine + 0xE7FFF3C, 4);
        if (zone == null || contextBytes == null) return null;
        uint context = BitConverter.ToUInt32(contextBytes, 0);
        var mode = context >= 0x10000 ? read(context + 0x23FFL, 1) : null;
        if (mode == null || mode[0] != 0) return null;
        int? owner = null;
        int wearers = 0;
        // 101C2C20 accepts native actors 0..7, including auxiliary actors.
        // A second aura or an unreadable active actor must not become a guess.
        for (int native = 0; native < 8; native++)
        {
            long pointer = engine + 0xDC6B750 + native * 0x1050L;
            var header = read(pointer, 0x20);
            if (header == null) return null;
            if (header[0] != 1 || header[0x10] != 0 || header[0x1E] != 0) continue;
            if (BitConverter.ToUInt16(header, 12) != native) return null;
            long extension = engine + 0xE2A32F0 + native * 0x9D0L;
            var flags = read(extension + 0x684, 4);
            var skills = read(extension + 0x7A2, 0x86);
            // 101C06A0 uses these cached skill sets only with flag 0x2000.
            // Skill 0x1F8 occupies bit zero at offsets 0x3F and 0x82.
            if (flags == null || skills == null || (BitConverter.ToUInt32(flags, 0) & 0x2000) == 0) return null;
            bool equipped = ((skills[0x3F] | skills[0x82]) & 1) != 0;
            if (equipped && ++wearers > 1) return null;
            long statePointer = extension + 0x554;
            var state = read(statePointer, 0x10);
            if (state == null) return null;
            uint effectPointer = BitConverter.ToUInt32(state, 0);
            int stage = state[0xE];
            if (!equipped)
            {
                if (effectPointer != 0 || stage != 0) return null;
                continue;
            }
            if (effectPointer < 0x10000)
            {
                if (stage != 0) return null;
                continue;
            }
            var effect = read(effectPointer, 0xF4);
            if (effect == null) return null;
            if (BitConverter.ToUInt16(effect, 0) == 0) continue;
            if (stage < 1 || stage > 3 || BitConverter.ToUInt32(effect, 0xAC) != pointer) return null;
            var actorZone = read(pointer + 0x7F8, 2);
            if (actorZone == null) return null;
            if (BitConverter.ToUInt16(effect, 0xF2) != BitConverter.ToUInt16(zone, 0)
                || !actorZone.SequenceEqual(zone)) continue;
            var stateAfter = read(statePointer, 0x10);
            var effectAfter = read(effectPointer, 0xF4);
            var headerAfter = read(pointer, 0x20);
            if (stateAfter == null || effectAfter == null || headerAfter == null
                || BitConverter.ToUInt32(stateAfter, 0) != effectPointer || stateAfter[0xE] != stage
                || BitConverter.ToUInt16(effectAfter, 0) == 0
                || BitConverter.ToUInt32(effectAfter, 0xAC) != pointer
                || BitConverter.ToUInt16(effectAfter, 0xF2) != BitConverter.ToUInt16(zone, 0)
                || !header.SequenceEqual(headerAfter)) return null;
            if (owner.HasValue) return null;
            owner = native;
        }
        return owner is >= 0 and < 4 ? owner : null;
    }
}
