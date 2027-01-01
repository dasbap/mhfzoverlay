using MHFZ_Overlay.Services.Memory;

namespace RainOverlay.Core;

public static class RainEquipmentReader
{
    public static EquipmentReading? Read(Func<long, int, byte[]?> read, long engine)
        => MemoryModuleResolver.IsKnownHgeEngine(read, engine) ? ReadKnownEngine(read, engine) : null;

    public static PartyEquipmentReading[] ReadParty(Func<long, int, byte[]?> read, long engine)
        => MemoryModuleResolver.IsKnownHgeEngine(read, engine) ? ReadPartyKnownEngine(read, engine) : Array.Empty<PartyEquipmentReading>();


    public static EquipmentReading? ReadLobbyEntry(byte[] entry)
    {
        if (entry.Length < 0xFC || entry[0x17] > 13
            || entry[0x88] != 1 || entry[0x89] is not (6 or 7)
            || !LobbyMarker(entry, 0x94, 0) || !LobbyMarker(entry, 0xAC, 2)
            || !LobbyMarker(entry, 0xB8, 3) || !LobbyMarker(entry, 0xC4, 4)
            || !LobbyMarker(entry, 0xD0, 5)) return null;
        var gear = new byte[0x70];
        Array.Copy(entry, 0x8A, gear, 0x62, 10);
        Array.Copy(entry, 0x96, gear, 0x02, 10);
        Array.Copy(entry, 0xAE, gear, 0x22, 10);
        Array.Copy(entry, 0xBA, gear, 0x32, 10);
        Array.Copy(entry, 0xC6, gear, 0x42, 10);
        Array.Copy(entry, 0xD2, gear, 0x52, 10);
        int weaponType = entry[0x17];
        int weaponId = BitConverter.ToUInt16(gear, 0x62);
        var pieces = new List<EquipmentPiece>();
        if (weaponId != 0)
        {
            var name = WeaponName(weaponType, weaponId) ?? $"ID 0x{weaponId:X4}";
            int level = gear[weaponType is 1 or 5 ? 0x65 : 0x64];
            pieces.Add(new("Arme", weaponId, name, level is >= 1 and <= 100 ? level : null,
                Decorations(gear, 0x62), Array.Empty<EquipmentSigil>()));
        }
        AddLobbyArmorPieces(pieces, gear);
        AddCuffs(pieces, entry.AsSpan(0xF8, 4).ToArray());
        return new EquipmentReading(pieces.ToArray()) { WeaponType = weaponType };
    }

    private static bool LobbyMarker(byte[] entry, int offset, int slot)
        => (entry[offset] is 0 or 1) && entry[offset + 1] == slot;

    private static void AddLobbyArmorPieces(List<EquipmentPiece> pieces, byte[] gear)
    {
        foreach (var part in new[]
        {
            ("Tête", "ArmorHead", "head", 0x22),
            ("Torse", "ArmorChest", "body", 0x32),
            ("Bras", "ArmorArms", "arms", 0x42),
            ("Taille", "ArmorWaist", "waist", 0x52),
            ("Jambes", "ArmorLegs", "legs", 0x02)
        })
        {
            int id = BitConverter.ToUInt16(gear, part.Item4);
            if (id == 0) continue;
            var name = RainGearNameCatalog.Find(part.Item3, id) ?? GearCatalog.Find(part.Item2, id) ?? $"ID 0x{id:X4}";
            pieces.Add(new(part.Item1, id, name, null, Decorations(gear, part.Item4), Array.Empty<EquipmentSigil>()));
        }
    }

    internal static PartyEquipmentReading[] ReadPartyKnownEngine(Func<long, int, byte[]?> rawRead, long engine)
    {
        byte[]? Read(long address, int length) => MemoryReadGuard.Read(rawRead, address, length);
        int? local = RainLocalActorReader.Read(Read, engine);
        if (local == null || local < 0 || local > 3) return Array.Empty<PartyEquipmentReading>();
        var result = new List<PartyEquipmentReading>();
        for (int actor = 0; actor < 4; actor++)
        {
            var member = RainPartyReader.Read(Read, engine, actor);
            if (member is not { Human: true }) continue;
            EquipmentReading? reading = actor == local.Value && local.Value == 0
                ? ReadKnownEngine(Read, engine)
                : null;
            reading ??= ReadNativeActor(Read, engine, actor, member);
            if (reading != null) result.Add(new(actor, member.Name, actor == local.Value, reading));
        }
        return result.ToArray();
    }

    internal static EquipmentReading? ReadKnownEngine(Func<long, int, byte[]?> rawRead, long engine)
    {
        byte[]? Read(long address, int length) => MemoryReadGuard.Read(rawRead, address, length);
        if (RainLocalActorReader.Read(Read, engine) != 0) return null;
        long actor = engine + 0xDC6B750;
        var area = Read(engine + 0xDC6BF48, 2);
        var quest = Read(engine + 0xEBEE53C, 2);
        var header = Read(actor, 0x12);
        if (area == null || quest == null || header == null || header[3] > 13) return null;
        var gear = Read(actor + 0x3A0, 0x70);
        if (gear == null) return null;
        var cuffs = Read(engine + 0xDC6C482, 4);
        int weaponType = header[3];
        var pieces = new List<EquipmentPiece>();
        int weaponId = BitConverter.ToUInt16(gear, 0x62);
        string? weaponName = WeaponName(weaponType, weaponId);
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
                if (name != null && value is > 0 and <= 255) effects.Add(new(name, unchecked((sbyte)value)));
            }
            sigilBlocks.Add((address, block));
            if (effects.Count > 0) sigils.Add(new(i + 1, effects.ToArray()));
        }
        int level = gear[weaponType is 1 or 5 ? 0x65 : 0x64];
        int? weaponPieceIndex = null;
        if (weaponName != null)
        {
            weaponPieceIndex = pieces.Count;
            pieces.Add(new("Arme", weaponId, weaponName, level is >= 1 and <= 100 ? level : null,
                weaponDecorations, sigils.ToArray()));
        }
        AddArmorPieces(pieces, gear);
        foreach (var block in sigilBlocks)
            if (!Same(block.Bytes, Read(block.Address, block.Bytes.Length)))
            {
                if (weaponPieceIndex is int index)
                    pieces[index] = pieces[index] with { Sigils = Array.Empty<EquipmentSigil>() };
                break;
            }
        if (cuffs != null && Same(cuffs, Read(engine + 0xDC6C482, 4)))
            AddCuffs(pieces, cuffs);
        var character = RainCharacterReader.Enrich(new(pieces.ToArray()) { WeaponType = weaponType }, Read, engine,
            BitConverter.ToUInt16(quest) != 0);
        var after = Read(actor + 0x3A0, 0x70);
        var headerAfter = Read(actor, 0x12);
        if (after == null || !gear.SequenceEqual(after) || headerAfter == null || !header.SequenceEqual(headerAfter)
            || !Same(area, Read(engine + 0xDC6BF48, 2)) || !Same(quest, Read(engine + 0xEBEE53C, 2))
            || RainLocalActorReader.Read(Read, engine) != 0) return null;
        return character;
    }

    private static EquipmentReading? ReadNativeActor(Func<long, int, byte[]?> read, long engine, int actorIndex,
        RainPartyReader.Member member)
    {
        long actor = engine + 0xDC6B750 + actorIndex * 0x1050L;
        var header = read(actor, 0x12);
        if (header == null || header[0] != 1 || header[0x10] != 0
            || BitConverter.ToUInt16(header, 12) != actorIndex || header[3] > 13) return null;
        var gear = read(actor + 0x3A0, 0x70);
        if (gear == null) return null;
        var pieces = new List<EquipmentPiece>();
        int weaponType = header[3];
        int weaponId = BitConverter.ToUInt16(gear, 0x62);
        string? weaponName = WeaponName(weaponType, weaponId);
        int level = gear[weaponType is 1 or 5 ? 0x65 : 0x64];
        if (weaponName != null)
            pieces.Add(new("Arme", weaponId, weaponName, level is >= 1 and <= 100 ? level : null,
                Decorations(gear, 0x62), Array.Empty<EquipmentSigil>()));
        AddArmorPieces(pieces, gear);
        var cuffs = read(actor + 0xD32, 4);
        if (cuffs != null && Same(cuffs, read(actor + 0xD32, 4))) AddCuffs(pieces, cuffs);
        var gearAfter = read(actor + 0x3A0, 0x70);
        var headerAfter = read(actor, 0x12);
        var memberAfter = RainPartyReader.Read(read, engine, actorIndex);
        if (gearAfter == null || !gear.SequenceEqual(gearAfter) || headerAfter == null || !header.SequenceEqual(headerAfter)
            || memberAfter == null || !memberAfter.Human || memberAfter.Name != member.Name) return null;
        var reading = new EquipmentReading(pieces.ToArray()) { WeaponType = weaponType };
        return RainCharacterReader.EnrichNativeSkills(reading, read, actor);
    }

    private static string? WeaponName(int type, int id)
    {
        var legacy = GearCatalog.Find(type is 1 or 5 or 10 ? "WeaponGunner" : "WeaponBlademaster", id);
        if (legacy != null && !legacy.Any(IsJapanese)) return legacy;
        return FeriasReferenceCatalog.Shared.Value.Find(type.ToString("X") + id.ToString("X4"))?.Name ?? legacy;
    }

    private static bool IsJapanese(char value)
    {
        int code = value;
        return code >= 0x3040 && code <= 0x30FF || code >= 0x3400 && code <= 0x9FFF || code >= 0xF900 && code <= 0xFAFF;
    }

    private static void AddArmorPieces(List<EquipmentPiece> pieces, byte[] gear)
    {
        foreach (var part in new[]
        {
            ("T\u00EAte", "ArmorHead", "head", 0x22),
            ("Torse", "ArmorChest", "body", 0x32),
            ("Bras", "ArmorArms", "arms", 0x42),
            ("Taille", "ArmorWaist", "waist", 0x52),
            ("Jambes", "ArmorLegs", "legs", 0x02)
        })
        {
            int id = BitConverter.ToUInt16(gear, part.Item4);
            var name = RainGearNameCatalog.Find(part.Item3, id) ?? GearCatalog.Find(part.Item2, id);
            if (name != null)
                pieces.Add(new(part.Item1, id, name, null, Decorations(gear, part.Item4), Array.Empty<EquipmentSigil>()));
        }
    }

    private static void AddCuffs(List<EquipmentPiece> pieces, byte[] cuffs)
    {
        for (int i = 0; i < 2; i++)
        {
            int id = BitConverter.ToUInt16(cuffs, i * 2);
            var name = GearCatalog.Find("Item", id);
            if (name != null)
                pieces.Add(new($"Cuff {i + 1}", id, name, null,
                    Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>()));
        }
    }

    private static bool Same(byte[] before, byte[]? after) => after != null && before.SequenceEqual(after);
    private static EquipmentDecoration[] Decorations(byte[] gear, int idOffset)
        => Enumerable.Range(0, 3).Select(slot => new { Slot = slot + 1, Id = BitConverter.ToUInt16(gear, idOffset + 4 + slot * 2) })
            .Select(d => new { d.Slot, d.Id, Name = GearCatalog.Find("Item", d.Id) }).Where(d => d.Name != null)
            .Select(d => new EquipmentDecoration(d.Slot, d.Id, d.Name!)).ToArray();
}
