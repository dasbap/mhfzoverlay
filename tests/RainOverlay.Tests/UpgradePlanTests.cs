using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class UpgradePlanTests
{
    private static ReferenceLevel Level(int level, int quantity = 1) => new(level, 100 + level, null, null, new[] { new ReferenceMaterial(10, quantity) }, 100);
    private static ReferenceEquipment Item(string key, ReferenceLevel[] levels, ReferenceParent[]? parents = null, string[]? next = null)
        => new(key, key, "test.htm", 1, parents ?? Array.Empty<ReferenceParent>(), levels, next ?? Array.Empty<string>());

    [Fact]
    public void SeveralLevelsIncludeEveryIntermediateRecipeAndKeepTheBaselineUnchanged()
    {
        var item = Item("h0001", new[] { Level(1), Level(2, 2), Level(3, 3) });
        var from = new EquipmentStage(item.Key, 1);
        var result = UpgradePlan.Resolve(new[] { item }, from, new(item.Key, 3));
        Assert.Equal(UpgradePlanStatus.Upgrade, result.Status); Assert.Equal(2, result.Steps.Length);
        Assert.Equal(5, Assert.Single(result.Materials!).Quantity);
        Assert.Equal(1, from.Level);
    }
    [Fact]
    public void TierUpgradeRequiresTheExplicitParentLevelAndIncludesTheNewTierRecipe()
    {
        var source = Item("a0001", new[] { Level(1), Level(2, 2) }, next: new[] { "a0002" });
        var target = Item("a0002", new[] { Level(1, 3) }, new[] { new ReferenceParent("a0001", 2) });
        var result = UpgradePlan.Resolve(new[] { source, target }, new("a0001", 1), new("a0002", 1));
        Assert.Equal(5, Assert.Single(result.Materials!).Quantity);
    }
    [Fact]
    public void LowerLevelIsAComparisonWithoutAnyRefundOrShoppingList()
    {
        var item = Item("h0001", new[] { Level(1), Level(2) });
        var result = UpgradePlan.Resolve(new[] { item }, new(item.Key, 2), new(item.Key, 1));
        Assert.Equal(UpgradePlanStatus.ComparisonOnly, result.Status); Assert.Null(result.Materials);
        Assert.Null(UpgradePlan.Total(new[] { result }));
    }
    [Fact]
    public void MissingIntermediateMaterialsInvalidateTheWholeCost()
    {
        var item = Item("h0001", new[] { Level(1), Level(2) with { Materials = null }, Level(3, 3) });
        var result = UpgradePlan.Resolve(new[] { item }, new(item.Key, 1), new(item.Key, 3));
        Assert.Equal(UpgradePlanStatus.Upgrade, result.Status); Assert.Null(result.Materials);
        Assert.Null(UpgradePlan.Total(new[] { result }));
    }
    [Fact]
    public void SeveralPiecesAggregateCommonMaterialsWithoutDroppingAnUnavailableSelection()
    {
        var item = Item("h0001", new[] { Level(1), Level(2, 3) });
        var plan = UpgradePlan.Resolve(new[] { item }, new(item.Key, 1), new(item.Key, 2));
        Assert.Equal(6, Assert.Single(UpgradePlan.Total(new[] { plan, plan })!).Quantity);
        var unavailable = UpgradePlan.Resolve(new[] { item }, new(item.Key, 99), new(item.Key, 2));
        Assert.Null(UpgradePlan.Total(new[] { plan, unavailable }));
    }
    [Fact]
    public void UnknownLevelAndUnknownTargetNeverUseTheFirstKnownLevel()
    {
        var item = Item("h0001", new[] { Level(1) });
        Assert.Equal(UpgradePlanStatus.Unavailable, UpgradePlan.Resolve(new[] { item }, new(item.Key, 0), new(item.Key, 1)).Status);
        Assert.Equal(UpgradePlanStatus.Unavailable, UpgradePlan.Resolve(new[] { item }, new(item.Key, 1), new("h0002", 1)).Status);
    }
    [Fact]
    public void TwoUpgradeRoutesDoNotInventOneCost()
    {
        var a = Item("a", new[] { Level(1) }, next: new[] { "b", "c" });
        var b = Item("b", new[] { Level(1) }, new[] { new ReferenceParent("a", 1) }, new[] { "d" });
        var c = Item("c", new[] { Level(1) }, new[] { new ReferenceParent("a", 1) }, new[] { "d" });
        var d = Item("d", new[] { Level(1) }, new[] { new ReferenceParent("b", 1), new ReferenceParent("c", 1) });
        var result = UpgradePlan.Resolve(new[] { a, b, c, d }, new("a", 1), new("d", 1));
        Assert.Equal(UpgradePlanStatus.Ambiguous, result.Status); Assert.Null(result.Materials);
    }
    [Fact]
    public void EmbeddedFeriasLanceHasTheDocumentedSuccessorAndExactMaterials()
    {
        var catalog = FeriasReferenceCatalog.Shared.Value;
        var from = catalog.Find("3412A")!; var to = catalog.Find("3412B")!;
        Assert.Contains("3412B", from.NextKeys); Assert.Equal(10, from.Rarity); Assert.Equal(11, to.Rarity);
        Assert.Equal(0, from.Levels[0].Affinity); Assert.Equal(519, from.Levels[0].TrueAttack);
        var result = UpgradePlan.Resolve(catalog.Family(from.Key), new(from.Key, 1), new(to.Key, 1));
        Assert.Equal(UpgradePlanStatus.Upgrade, result.Status);
        Assert.Equal(new[] { new ReferenceMaterial(0x3A6E, 2), new ReferenceMaterial(0x3A71, 1), new ReferenceMaterial(0x3A76, 5) }, result.Materials);
    }
    [Fact]
    public void EmbeddedArmorPreservesItsRealMaxLevelAndRequiredPredecessor()
    {
        var catalog = FeriasReferenceCatalog.Shared.Value;
        var zf = catalog.Find("h2E93")!; var zy = catalog.Find("h2E94")!;
        Assert.Single(zf.Levels); Assert.Equal(7, zy.Levels.Length);
        Assert.Equal(400, zf.Levels[0].Defense);
        Assert.Equal(new ReferenceParent(zf.Key, 1), Assert.Single(zy.Parents));
        Assert.Equal(new[] { new ReferenceMaterial(0x37BB, 20), new ReferenceMaterial(0x37BD, 3),
            new ReferenceMaterial(0x37C7, 1), new ReferenceMaterial(0x37C3, 5) }, zy.Levels[0].Materials);
    }
    [Fact]
    public void ReferenceIdentityRequiresBothSlotIdAndRecognizedName()
    {
        var catalog = FeriasReferenceCatalog.Shared.Value;
        var piece = new EquipmentPiece("Arme", 16682, "Anol Lance \"Wunsch\"", null, Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>());
        Assert.Equal("3412A", catalog.Match(piece, 3)!.Key);
        Assert.Null(catalog.Match(piece with { Name = "Different Rain weapon" }, 3));
        Assert.Null(catalog.Match(piece, 2));
    }
    [Fact]
    public void AllFivePreviouslyObservedArmorPiecesHaveAnExactReferenceMatch()
    {
        var catalog = FeriasReferenceCatalog.Shared.Value;
        foreach (var part in new[] { ("Tête", "ArmorHead", 11923), ("Torse", "ArmorChest", 12540),
            ("Bras", "ArmorArms", 10989), ("Taille", "ArmorWaist", 11211), ("Jambes", "ArmorLegs", 12385) })
        {
            var piece = new EquipmentPiece(part.Item1, part.Item3, GearCatalog.Find(part.Item2, part.Item3)!, null,
                Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>());
            Assert.NotNull(catalog.Match(piece, 3));
        }
    }
    [Fact]
    public void CorruptOrTruncatedReferenceArchiveIsRejected()
    {
        Assert.Throws<InvalidDataException>(() => new FeriasReferenceCatalog(() => new MemoryStream(new byte[20])));
        var bytes = System.Text.Encoding.ASCII.GetBytes("RFRC0001").Concat(BitConverter.GetBytes(int.MaxValue)).ToArray();
        Assert.Throws<InvalidDataException>(() => new FeriasReferenceCatalog(() => new MemoryStream(bytes)));
    }
}
