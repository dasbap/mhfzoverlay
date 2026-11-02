namespace RainOverlay.Core;

public sealed record ReferenceMaterial(int ItemId, int Quantity);
public sealed record ReferenceLevel(int Number, int? Defense, int? TrueAttack, int? Affinity,
    ReferenceMaterial[]? Materials, long? Zenny);
public sealed record ReferenceParent(string Key, int Level);
public sealed record ReferenceEquipment(string Key, string Name, string SourcePath, int? Rarity,
    ReferenceParent[] Parents, ReferenceLevel[] Levels, string[] NextKeys);
public sealed record ReferenceBlock(long Offset, int Length);
public sealed record ReferenceIndex(string SourceCommit, string SourceUrl,
    Dictionary<string, int> Items, ReferenceBlock[] Blocks);
