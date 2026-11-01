using MHFZ_Overlay.Models.Collections;

namespace RainOverlay.Core;

/// <summary>Names from the original overlay, resolved locally without memory or network reads.</summary>
public static class MonsterNameCatalog
{
    public static string? Find(int id)
    {
        if (id <= 0 || id > byte.MaxValue) return null;
        // These three alternate-name branches in the original do not depend on quest/rank.
        if (id == 65) return "Teostra";
        if (id == 95) return "Doragyurosu";
        if (id == 106) return "Odibatorasu";
        // Rank-dependent entries deliberately remain absent until that context is validated.
        if (!MonsterNames.MonsterNameID.TryGetValue(id, out var name) || name is "UNK" or "Dummy" or "None") return null;
        // UNKNOWN at ID 100 is an actual name in the source catalog, unlike the UNK placeholders.
        return name;
    }
    public static string Display(int id) => Find(id) ?? $"Monstre {id}";
}
