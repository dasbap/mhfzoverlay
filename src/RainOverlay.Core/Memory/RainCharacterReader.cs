using MHFZ_Overlay.Services.Memory;

namespace RainOverlay.Core;

/// <summary>Called only inside a signature-checked, local-zero equipment acquisition.</summary>
internal static class RainCharacterReader
{
    internal static EquipmentReading Enrich(EquipmentReading gear, Func<long, int, byte[]?> rawRead, long engine, bool inQuest)
    {
        byte[]? Read(long offset, int length) => MemoryReadGuard.Read(rawRead, engine + offset, length);
        // Capture all fields before verifying them again. Dynamic or partial fields disappear
        // independently; they must not suppress stable equipment or become fabricated zeroes.
        var defenseAttack = Read(0xDC6BEF8, 4);
        var attack = Read(0xE7FE4F0, 2);
        // These combat fields are zero/stale in town, even with a valid equipment block.
        var health = inQuest ? Read(0xE7FE178, 2) : null;
        var stamina = inQuest ? Read(0xDC6BF4C, 2) : null;
        var resistance = Read(0xDC6C360, 20); // actor zero + 0xC10, same as RainPartyReader
        var skills = Read(0xDC6C31C, 38);
        var automatic = Read(0xDC6C346, 14);
        var zenith = Read(0xDCD1DC8, 14);
        byte[]? Stable(byte[]? before, long offset) => before != null
            && Read(offset, before.Length) is byte[] after && before.SequenceEqual(after) ? before : null;
        defenseAttack = Stable(defenseAttack, 0xDC6BEF8);
        attack = Stable(attack, 0xE7FE4F0);
        health = Stable(health, 0xE7FE178);
        stamina = Stable(stamina, 0xDC6BF4C);
        resistance = Stable(resistance, 0xDC6C360);
        ResistanceProbe.Record(engine, resistance);
        skills = Stable(skills, 0xDC6C31C);
        automatic = Stable(automatic, 0xDC6C346);
        zenith = Stable(zenith, 0xDCD1DC8);
        int? defense = PositiveWord(defenseAttack, 0);
        float[]? values = resistance == null ? null
            : Enumerable.Range(0, 5).Select(i => BitConverter.ToSingle(resistance, i * 4)).ToArray();
        if (defense == null || values?.Any(v => !float.IsFinite(v) || v is < -1000 or > 1000) == true) values = null;
        var trueAttack = PositiveWord(defenseAttack, 2);
        var stats = new PlayerStatistics(defense, PositiveWord(attack, 0), trueAttack,
            Word(health), Word(stamina), values)
        {
            DisplayedAttack = WeaponAttackDisplay.FromTrueAttack(trueAttack, gear.WeaponType)
        };
        return gear with
        {
            Statistics = stats,
            ActiveSkills = Skills(skills, "SkillArmor"),
            AutomaticSkills = Skills(automatic, "SkillArmor", new (int Offset, string? Source)[]
            {
                (12, "Arme"), (4, "Tête"), (6, "Torse"), (8, "Bras"), (10, "Taille"), (0, "Jambes")
            }),
            ZenithSkills = Skills(zenith, "SkillZenith")
        };
    }

    internal static EquipmentReading EnrichNativeSkills(EquipmentReading gear, Func<long, int, byte[]?> rawRead, long actor)
    {
        byte[]? Read(long offset, int length) => MemoryReadGuard.Read(rawRead, actor + offset, length);
        var active = Read(0xBCC, 38);
        var automatic = Read(0xBF6, 14);
        byte[]? Stable(byte[]? before, long offset) => before != null && Read(offset, before.Length) is byte[] after && before.SequenceEqual(after) ? before : null;
        active = Stable(active, 0xBCC);
        automatic = Stable(automatic, 0xBF6);
        return gear with
        {
            ActiveSkills = Skills(active, "SkillArmor"),
            AutomaticSkills = Skills(automatic, "SkillArmor", new (int Offset, string? Source)[]
            {
                (12, "Arme"), (4, "Tete"), (6, "Torse"), (8, "Bras"), (10, "Taille"), (0, "Jambes")
            })
        };
    }
    private static int? Word(byte[]? data) => data == null || BitConverter.ToUInt16(data) == ushort.MaxValue
        ? null : BitConverter.ToUInt16(data);
    private static int? PositiveWord(byte[]? data, int offset) => data != null
        && BitConverter.ToUInt16(data, offset) is > 0 and < ushort.MaxValue
        ? BitConverter.ToUInt16(data, offset) : null;
    private static EquipmentSkill[]? Skills(byte[]? bytes, string table, (int Offset, string? Source)[]? sources = null)
    {
        if (bytes == null) return null;
        var result = new List<EquipmentSkill>();
        var offsets = sources ?? Enumerable.Range(0, bytes.Length / 2).Select(i => (i * 2, (string?)null)).ToArray();
        for (int i = 0; i < offsets.Length; i++)
        {
            int id = BitConverter.ToUInt16(bytes, offsets[i].Item1);
            var name = GearCatalog.Find(table, id);
            // Rain's label for native skill 499 was observed in the supplied game sheet.
            if (table == "SkillArmor" && id == 499 && name != null) name = "Crit Conversion";
            if (name != null) result.Add(new(i + 1, id, name, offsets[i].Item2, SkillDescriptionCatalog.Find(name, table == "SkillZenith")));
        }
        return result.ToArray();
    }
}

internal static class ResistanceProbe
{
    private static readonly object Gate = new();
    private static string? lastSample;

    internal static void Record(long engine, byte[]? bytes)
    {
        string raw = bytes == null ? "unreadable" : Convert.ToHexString(bytes);
        lock (Gate)
        {
            if (raw == lastSample) return;
            lastSample = raw;
            try
            {
                string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MHFZ Overlay", "diagnostics");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, "resistance-probe.log");
                string values = bytes == null ? "unavailable" : string.Join(", ", Enumerable.Range(0, 5).Select(i => BitConverter.ToSingle(bytes, i * 4).ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
                string line = $"{DateTimeOffset.Now:O} engine=0x{engine:X} address=engine+0xDC6C360 raw={raw} float32=[{values}] expected_sheet=[54,0,2,0,2] order=unverified{Environment.NewLine}";
                File.AppendAllText(path, line);
            }
            catch
            {
            }
        }
    }
}