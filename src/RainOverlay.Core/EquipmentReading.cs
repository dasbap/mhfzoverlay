namespace RainOverlay.Core;

public sealed record EquipmentDecoration(int Slot, int Id, string Name);
public sealed record SigilEffect(string Name, int Value);
public sealed record EquipmentSigil(int Index, SigilEffect[] Effects);
public sealed record EquipmentPiece(string Slot, int Id, string Name, int? Level,
    EquipmentDecoration[] Decorations, EquipmentSigil[] Sigils);
public sealed record EquipmentReading(EquipmentPiece[] Pieces);
