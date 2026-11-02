namespace RainOverlay.Core;

public static class FeriasAppearance
{
    // Reference palette from the original overlay's docs/palette.md. Never used as a read Rain rarity.
    public static string? RarityColor(int? rarity) => rarity switch
    {
        >= 1 and <= 3 => "#EFEFE9", 4 => "#73CB8D", 5 => "#ED93A4", 6 => "#96B5FD",
        7 => "#FF985D", 8 => "#FFFD2E", 9 => "#C8FF6A", 10 => "#68ECEC",
        11 => "#CBA6FA", 12 => "#FF435D", _ => null
    };
    public static int? ArmorIcon(string slot) => slot switch
    {
        "Tête" => 76, "Torse" => 77, "Bras" => 78, "Taille" => 79, "Jambes" => 74, _ => null
    };
}
