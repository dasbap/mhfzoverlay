namespace RainOverlay.Core;

/// <summary>Catalog labels only. Never claims a rarity, upgrade level or dye color.</summary>
public static class EquipmentAppearance
{
    public static string? ZenithLabel(EquipmentPiece piece)
        => piece.Slot.StartsWith("Cuff", StringComparison.Ordinal) ? null
            : piece.Name.Split(' ').FirstOrDefault(word => word is "Z" or "ZF" or "ZY" or "ZP");

    public static string? WeaponIcon(int? type) => type switch
    {
        0 => "Great_Sword", 1 => "Heavy_Bowgun", 2 => "Hammer", 3 => "Lance",
        4 => "Sword_and_Shield", 5 => "Light_Bowgun", 6 => "Dual_Blades", 7 => "Long_Sword",
        8 => "Hunting_Horn", 9 => "Gunlance", 10 => "Bow", 11 => "Tonfa",
        12 => "Switch_Axe", 13 => "Magnet_Spike", _ => null
    };
}
