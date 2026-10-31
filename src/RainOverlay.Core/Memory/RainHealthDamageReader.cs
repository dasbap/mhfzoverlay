namespace MHFZ_Overlay.Services.Memory;

using System;

public static class RainHealthDamageReader
{
    public sealed record Sample(long Entity, int Health, int? Actor, ushort[] Counters);

    public static Sample? Read(Func<long, int, byte[]?> read, long engine, long root, int slot)
    {
        var rawRead = read;
        read = (a, n) => MemoryReadGuard.Read(rawRead, a, n);
        var entity = HgeMonsterHealthReader.FindEntity(read, engine, root, slot);
        if (!entity.HasValue) return null;
        int? hp = HgeMonsterHealthReader.Read(read, engine, root, slot);
        var state = read(entity.Value + 0x84C, 0x80);
        if (!hp.HasValue || state == null) return null;
        var counters = new ushort[4];
        for (int i = 0; i < 4; i++) counters[i] = BitConverter.ToUInt16(state, i * 2);
        uint descriptor = BitConverter.ToUInt32(state, 0x7C);
        // Tonfa stack consumption explicitly clears +0x8C8 (1087012A /
        // 10870246 in the reference engine). Old part-owner bytes do not prove
        // who triggered that shared effect when this descriptor is absent.
        int? actor = null;
        if (descriptor >= 0x10000)
        {
            var ownerBytes = read(descriptor + 0xAC, 4);
            if (ownerBytes != null)
            {
                uint owner = BitConverter.ToUInt32(ownerBytes, 0);
                long relative = owner - (engine + 0xDC6B750);
                if (relative >= 0 && relative < 4 * 0x1050 && relative % 0x1050 == 0)
                {
                    var header = read(owner, 0x12);
                    int index = (int)(relative / 0x1050);
                    if (header != null && header[0] == 1 && header[0x10] == 0
                        && BitConverter.ToUInt16(header, 12) == index) actor = index;
                }
                var ownerAfter = read(descriptor + 0xAC, 4);
                if (ownerAfter == null || BitConverter.ToUInt32(ownerAfter, 0) != owner) actor = null;
            }
        }

        // Different pending body-part sources mean a single last-hit pointer
        // cannot safely identify the owner of the whole health change.
        if (actor.HasValue)
        {
            var sources = read(entity.Value + 0xCDE, 8);
            for (int part = 0; part < 8; part++)
                if (BitConverter.ToInt16(state, 8 + part * 2) > 0
                    && (sources == null || sources[part] != actor.Value))
                {
                    actor = null;
                    break;
                }
        }
        var descriptorAfter = read(entity.Value + 0x8C8, 4);
        int? hpAfter = HgeMonsterHealthReader.Read(read, engine, root, slot);
        if (hpAfter != hp || HgeMonsterHealthReader.FindEntity(read, engine, root, slot) != entity) return null;
        if (descriptorAfter == null || BitConverter.ToUInt32(descriptorAfter, 0) != descriptor) actor = null;
        return new Sample(entity.Value, hp.Value, actor, counters);
    }
}

