namespace RainOverlay.Core;

/// <summary>Weapon class display units from the original GetMultFromWeaponType table.
/// This converts an observed native attack; it never computes bonuses from equipment or skills.</summary>
public static class WeaponAttackDisplay
{
    public static int? FromTrueAttack(int? raw, int? weaponType)
    {
        int? tenths = weaponType switch
        {
            0 or 7 => 48, 4 or 6 => 14, 2 or 8 => 52, 12 or 13 => 54,
            3 or 9 => 23, 1 or 5 or 10 => 12, 11 => 18, _ => null
        };
        return raw is > 0 and < ushort.MaxValue && tenths.HasValue
            ? raw.Value * tenths.Value / 10 : null;
    }
}
