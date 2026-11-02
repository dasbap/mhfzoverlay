using MHFZ_Overlay.Services.Memory;

namespace RainOverlay.Core;

/// <summary>Original local-player HGE offsets, read-only. Never extrapolated to allies.</summary>
public static class RainEquipmentReader
{
    public static EquipmentReading? Read(Func<long, int, byte[]?> read, long engine)
        => MemoryModuleResolver.IsKnownHgeEngine(read, engine) ? ReadKnownEngine(read, engine) : null;

    internal static EquipmentReading? ReadKnownEngine(Func<long, int, byte[]?> rawRead, long engine)
    {
        byte[]? Read(long address, int length) => MemoryReadGuard.Read(rawRead, address, length);
        // The historical equipment accessors are fixed to native actor zero.
        // A nonzero local slot must not display somebody else's gear.
        if (RainLocalActorReader.Read(Read, engine) != 0) return null;
        long actor = engine + 0xDC6B750;
        var area = Read(engine + 0xDC6BF48, 2);
        var quest = Read(engine + 0xEBEE53C, 2);
        var header = Read(actor, 0x12);
        if (area == null || BitConverter.ToUInt16(area) == 0 || quest == null || header == null
            || header[3] > 13) return null;
        var gear = Read(actor + 0x3A0, 0x70);
        if (gear == null) return null;
        var cuffs = Read(engine + 0xDC6C482, 4);
        int weaponType = header[3];
        var pieces = new List<EquipmentPiece>();
        int weaponId = BitConverter.ToUInt16(gear, 0x62);
        string? weaponName = GearCatalog.Find(weaponType is 1 or 5 or 10 ? "WeaponGunner" : "WeaponBlademaster", weaponId);
        // A named equipped weapon is required before accepting this local equipment block.
        if (weaponName == null) return null;
        var weaponDecorations = Decorations(gear, 0x62);
        int freeSlots = Enumerable.Range(0, 3).Count(i => BitConverter.ToUInt16(gear, 0x66 + i * 2) == 0);
        var sigils = new List<EquipmentSigil>();
        var sigilBlocks = new List<(long Address, byte[] Bytes)>();
        for (int i = 0; i < freeSlots; i++)
        {
            long address = engine + (i == 2 ? 0xE831234 : 0xE830E14 + i * 12L);
            var block = Read(address, 12);
            if (block == null) continue;
            var effects = new List<SigilEffect>();
            for (int effect = 0; effect < 3; effect++)
            {
                int id = BitConverter.ToUInt16(block, effect * 2);
                int value = BitConverter.ToUInt16(block, 6 + effect * 2);
                var name = GearCatalog.Find("SkillSigil", id);
                // Native legacy values are signed bytes stored in words; reject other encodings.
                if (name != null && value is > 0 and <= 255) effects.Add(new(name, unchecked((sbyte)value)));
            }
            sigilBlocks.Add((address, block));
            if (effects.Count > 0) sigils.Add(new(i + 1, effects.ToArray()));
        }
        int level = gear[weaponType is 1 or 5 ? 0x65 : 0x64];
        pieces.Add(new("Arme", weaponId, weaponName, level is >= 1 and <= 100 ? level : null,
            weaponDecorations, sigils.ToArray()));
        foreach (var part in new[] { ("Tête", "ArmorHead", 0x22), ("Torse", "ArmorChest", 0x32),
            ("Bras", "ArmorArms", 0x42), ("Taille", "ArmorWaist", 0x52), ("Jambes", "ArmorLegs", 0x02) })
        {
            int id = BitConverter.ToUInt16(gear, part.Item3);
            var name = GearCatalog.Find(part.Item2, id);
            if (name != null) pieces.Add(new(part.Item1, id, name, null, Decorations(gear, part.Item3), Array.Empty<EquipmentSigil>()));
        }
        // Failed/torn sigils are omitted independently; never replaced by an empty or invented sigil.
        foreach (var block in sigilBlocks)
            if (!Same(block.Bytes, Read(block.Address, block.Bytes.Length)))
            {
                pieces[0] = pieces[0] with { Sigils = Array.Empty<EquipmentSigil>() };
                break;
            }
        if (cuffs != null && Same(cuffs, Read(engine + 0xDC6C482, 4)))
            for (int i = 0; i < 2; i++)
            {
                int id = BitConverter.ToUInt16(cuffs, i * 2);
                var name = GearCatalog.Find("Item", id);
                if (name != null) pieces.Add(new($"Cuff {i + 1}", id, name, null,
                    Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>()));
            }
        var character = RainCharacterReader.Enrich(new(pieces.ToArray()) { WeaponType = weaponType }, Read, engine,
            BitConverter.ToUInt16(quest) != 0);
        var after = Read(actor + 0x3A0, 0x70);
        var headerAfter = Read(actor, 0x12);
        if (after == null || !gear.SequenceEqual(after) || headerAfter == null || !header.SequenceEqual(headerAfter)
            || !Same(area, Read(engine + 0xDC6BF48, 2)) || !Same(quest, Read(engine + 0xEBEE53C, 2))
            || RainLocalActorReader.Read(Read, engine) != 0) return null;
        return character;
    }

    private static bool Same(byte[] before, byte[]? after) => after != null && before.SequenceEqual(after);
    private static EquipmentDecoration[] Decorations(byte[] gear, int idOffset)
        => Enumerable.Range(0, 3).Select(slot => new { Slot = slot + 1, Id = BitConverter.ToUInt16(gear, idOffset + 4 + slot * 2) })
            .Select(d => new { d.Slot, d.Id, Name = GearCatalog.Find("Item", d.Id) }).Where(d => d.Name != null)
            .Select(d => new EquipmentDecoration(d.Slot, d.Id, d.Name!)).ToArray();
}
