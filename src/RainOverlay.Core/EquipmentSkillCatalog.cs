using System.IO.Compression;
using System.Text.Json;

namespace RainOverlay.Core;

public static class EquipmentSkillCatalog
{
    private sealed record EquipmentData(int[][] Points, int ZenithSkill);
    private sealed record AutomaticSkillData(bool IsArmor, int EquipmentType, int EquipmentId, int SkillId);
    private sealed class Catalog
    {
        public Dictionary<string, Dictionary<int, EquipmentData>> Armor { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<int, EquipmentData> Decorations { get; set; } = new();
        public Dictionary<string, Dictionary<int, int>> Weapons { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<int, int[][]> SkillTrees { get; set; } = new();
        public AutomaticSkillData[] AutomaticSkills { get; set; } = Array.Empty<AutomaticSkillData>();
    }

    private static readonly Lazy<Catalog> Data = new(Load);

    private static Catalog Load()
    {
        using var resource = typeof(EquipmentSkillCatalog).Assembly.GetManifestResourceStream("RainOverlay.EquipmentSkills.json.gz")
            ?? throw new InvalidOperationException("Equipment skill catalog is missing.");
        using var gzip = new GZipStream(resource, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<Catalog>(gzip, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Equipment skill catalog is invalid.");
    }

    public static bool Matches(EquipmentReading left, EquipmentReading right)
    {
        if (left.WeaponType != right.WeaponType) return false;
        static string Key(EquipmentPiece piece)
            => $"{piece.Slot}:{piece.Id}:{string.Join(",", piece.Decorations.Select(d => d.Id).OrderBy(id => id))}";
        var a = left.Pieces.Select(Key).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        var b = right.Pieces.Select(Key).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        return a.SequenceEqual(b, StringComparer.Ordinal);
    }
    public static EquipmentReading Enrich(EquipmentReading reading)
    {
        var catalog = Data.Value;
        var points = new Dictionary<int, int>();
        var zenith = new Dictionary<int, HashSet<string>>();
        var automatic = new Dictionary<int, HashSet<string>>();

        void AddZenith(int id, string source)
        {
            if (id <= 0 || GearCatalog.Find("SkillZenith", id) == null) return;
            if (!zenith.TryGetValue(id, out var sources))
                zenith[id] = sources = new HashSet<string>(StringComparer.Ordinal);
            sources.Add(source);
        }

        void AddPoints(EquipmentData data, string source)
        {
            foreach (var pair in data.Points)
            {
                if (pair.Length < 2 || pair[0] <= 0 || pair[1] == 0) continue;
                points[pair[0]] = points.GetValueOrDefault(pair[0]) + pair[1];
            }
            AddZenith(data.ZenithSkill, source);
        }

        void AddDecoration(int id, string source)
        {
            if (!catalog.Decorations.TryGetValue(id, out var data)) return;
            foreach (var pair in data.Points)
            {
                if (pair.Length < 2 || pair[0] <= 0 || pair[1] == 0) continue;
                points[pair[0]] = points.GetValueOrDefault(pair[0]) + pair[1];
            }
            AddZenith(data.ZenithSkill, source);
        }

        foreach (var piece in reading.Pieces)
        {
            var armorSlot = piece.Slot switch
            {
                "T\u00EAte" => "head",
                "Torse" => "body",
                "Bras" => "arms",
                "Taille" => "waist",
                "Jambes" => "legs",
                _ => null
            };

            if (armorSlot != null && catalog.Armor.TryGetValue(armorSlot, out var armor)
                && armor.TryGetValue(piece.Id, out var armorData))
                AddPoints(armorData, piece.Slot);

            if (piece.Slot == "Arme")
            {
                var weaponTable = reading.WeaponType is 1 or 5 or 10 ? "ranged" : "melee";
                if (catalog.Weapons.TryGetValue(weaponTable, out var weapons)
                    && weapons.TryGetValue(piece.Id, out var weaponZenith))
                    AddZenith(weaponZenith, "Arme");
            }

            foreach (var decoration in piece.Decorations)
                AddDecoration(decoration.Id, $"{piece.Slot} decoration {decoration.Slot}");

            if (piece.Slot.StartsWith("Cuff", StringComparison.OrdinalIgnoreCase))
                AddDecoration(piece.Id, piece.Slot);

            var equipmentType = piece.Slot switch
            {
                "Jambes" => 0,
                "T\u00EAte" => 2,
                "Torse" => 3,
                "Bras" => 4,
                "Taille" => 5,
                "Arme" => reading.WeaponType is 1 or 5 or 10 ? 7 : 6,
                _ => -1
            };
            if (equipmentType < 0) continue;
            bool isArmor = equipmentType <= 5;
            foreach (var entry in catalog.AutomaticSkills.Where(a =>
                a.IsArmor == isArmor && a.EquipmentType == equipmentType && a.EquipmentId == piece.Id))
            {
                if (!automatic.TryGetValue(entry.SkillId, out var sources))
                    automatic[entry.SkillId] = sources = new HashSet<string>(StringComparer.Ordinal);
                sources.Add(piece.Slot);
            }
        }

        var activeSkills = new List<EquipmentSkill>();
        var activeFamilies = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in points.OrderBy(p => p.Key))
        {
            if (!catalog.SkillTrees.TryGetValue(pair.Key, out var thresholds)) continue;
            var negative = thresholds.Take(3)
                .Where(x => x.Length >= 2 && pair.Value <= x[0] && x[1] > 0)
                .OrderBy(x => x[0])
                .FirstOrDefault();
            var positive = thresholds.Skip(3)
                .Where(x => x.Length >= 2 && pair.Value >= x[0] && x[1] > 0)
                .OrderByDescending(x => x[0])
                .FirstOrDefault();
            var selected = positive ?? negative;
            if (selected == null) continue;
            int id = selected[1];
            string name = GearCatalog.Find("SkillArmor", id) ?? $"ID 0x{id:X4}";
            int plus = name.LastIndexOf('+');
            int level = plus >= 0 && int.TryParse(name.AsSpan(plus + 1), out int parsed) ? parsed : 0;
            string family = level > 0 ? name[..plus] : name;
            if (activeFamilies.TryGetValue(family, out int existing))
            {
                var previous = activeSkills[existing];
                int previousPlus = previous.Name.LastIndexOf('+');
                int previousLevel = previousPlus >= 0 && int.TryParse(previous.Name.AsSpan(previousPlus + 1), out int previousParsed) ? previousParsed : 0;
                if (previousLevel >= level) continue;
                activeSkills[existing] = new(existing, id, name, $"{pair.Value} pts - tree {pair.Key}", SkillDescriptionCatalog.Find(name));
                continue;
            }
            activeFamilies[family] = activeSkills.Count;
            activeSkills.Add(new(activeSkills.Count, id, name, $"{pair.Value} pts - tree {pair.Key}", SkillDescriptionCatalog.Find(name)));
        }

        var automaticSkills = automatic.OrderBy(p => p.Key).Select(pair =>
        {
            string name = GearCatalog.Find("SkillArmor", pair.Key) ?? $"ID 0x{pair.Key:X4}";
            return new EquipmentSkill(0, pair.Key, name, string.Join(", ", pair.Value), SkillDescriptionCatalog.Find(name));
        }).ToArray();

        var zenithSkills = zenith.OrderBy(p => p.Key).Select(pair =>
        {
            string name = GearCatalog.Find("SkillZenith", pair.Key) ?? $"ID 0x{pair.Key:X4}";
            return new EquipmentSkill(0, pair.Key, name, string.Join(", ", pair.Value), SkillDescriptionCatalog.Find(name, true));
        }).ToArray();

        return reading with
        {
            ActiveSkills = activeSkills.ToArray(),
            AutomaticSkills = automaticSkills,
            ZenithSkills = zenithSkills
        };
    }
}
