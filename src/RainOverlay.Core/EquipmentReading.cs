namespace RainOverlay.Core;

public sealed record EquipmentDecoration(int Slot, int Id, string Name);
public sealed record SigilEffect(string Name, int Value);
public sealed record EquipmentSigil(int Index, SigilEffect[] Effects);
public sealed record EquipmentPiece(string Slot, int Id, string Name, int? Level,
    EquipmentDecoration[] Decorations, EquipmentSigil[] Sigils);
public sealed record EquipmentSkill(int Slot, int Id, string Name, string? Source = null, string? Description = null);
public sealed record PlayerStatistics(int? Defense, int? Attack, int? TrueAttack, int? Health,
    int? Stamina, float[]? Resistances)
{
    public int? DisplayedAttack { get; init; }
}
public sealed record EquipmentReading(EquipmentPiece[] Pieces)
{
    public int? WeaponType { get; init; }
    public PlayerStatistics? Statistics { get; init; }
    public EquipmentSkill[]? ActiveSkills { get; init; }
    public EquipmentSkill[]? AutomaticSkills { get; init; }
    public EquipmentSkill[]? ZenithSkills { get; init; }
}

public sealed record PartyEquipmentReading(int NativeActor, string Name, bool IsLocal, EquipmentReading Equipment);
