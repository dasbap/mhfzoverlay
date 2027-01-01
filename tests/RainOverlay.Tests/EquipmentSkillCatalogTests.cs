using Xunit;
using RainOverlay.Core;

namespace RainOverlay.Tests;

public sealed class EquipmentSkillCatalogTests
{
    [Fact]
    public void ReconstructsActiveAndZenithSkillsFromLobbyEquipment()
    {
        static EquipmentDecoration[] Decorations(params int[] ids)
            => ids.Select((id, index) => new EquipmentDecoration(index + 1, id, $"Deco {id}")).ToArray();

        var pieces = new[]
        {
            new EquipmentPiece("Arme", 17147, "Divine Caduceus", 1, Decorations(13677, 13676, 13676), Array.Empty<EquipmentSigil>()),
            new EquipmentPiece("T\u00EAte", 14131, "Alisys ZP Head", null, Decorations(15071, 15071, 15071), Array.Empty<EquipmentSigil>()),
            new EquipmentPiece("Torse", 12985, "Rabius ZP Mail", null, Decorations(15071, 15071, 15236), Array.Empty<EquipmentSigil>()),
            new EquipmentPiece("Bras", 13200, "Harudo ZY Arms", null, Decorations(15236, 12547, 12547), Array.Empty<EquipmentSigil>()),
            new EquipmentPiece("Taille", 13210, "Baruragaru F Coil", null, Decorations(12547, 12547, 12547), Array.Empty<EquipmentSigil>()),
            new EquipmentPiece("Jambes", 12385, "Anorupatisu ZY Greaves", null, Decorations(16522, 14769, 14769), Array.Empty<EquipmentSigil>()),
            new EquipmentPiece("Cuff 1", 13889, "Wind Res Up SZ", null, Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>()),
            new EquipmentPiece("Cuff 2", 16251, "Tonfa G", null, Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>())
        };

        var result = EquipmentSkillCatalog.Enrich(new EquipmentReading(pieces) { WeaponType = 11 });

        Assert.Equal(
            new[] { 400, 413, 455, 460, 466, 480, 492, 501, 502, 504, 514, 516, 521, 522, 524 },
            result.ActiveSkills!.Select(skill => skill.Id).OrderBy(id => id));
        Assert.Equal(new[] { 20, 34, 47, 49 }, result.ZenithSkills!.Select(skill => skill.Id).OrderBy(id => id));
        Assert.Contains(result.ActiveSkills!, skill => skill.Name == "Strong Attack+6");
        Assert.Contains(result.ZenithSkills!, skill => skill.Name == "Wind Res Up+1");
    }
    [Fact]
    public void MatchesNativeSkillsOnlyForTheSameEquipmentAndDecorations()
    {
        var decoration = new EquipmentDecoration(1, 13676, "Decoration");
        var piece = new EquipmentPiece("Arme", 17147, "Weapon", 1, new[] { decoration }, Array.Empty<EquipmentSigil>());
        var left = new EquipmentReading(new[] { piece }) { WeaponType = 11 };
        var same = new EquipmentReading(new[] { piece with { Name = "Other display name" } }) { WeaponType = 11 };
        var changed = new EquipmentReading(new[] { piece with { Decorations = new[] { new EquipmentDecoration(1, 13677, "Other") } } }) { WeaponType = 11 };
        Assert.True(EquipmentSkillCatalog.Matches(left, same));
        Assert.False(EquipmentSkillCatalog.Matches(left, changed));
    }
    [Fact]
    public void LobbyUsesNativeEquipmentWhenTownAppearanceDiffers()
    {
        var townSkin = new EquipmentReading(new[]
        {
            new EquipmentPiece("Tête", 100, "Town skin", null, Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>())
        }) { WeaponType = 3 };
        var actualGear = new EquipmentReading(new[]
        {
            new EquipmentPiece("Tête", 200, "Actual armor", null, Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>())
        }) { WeaponType = 11, ActiveSkills = new[] { new EquipmentSkill(0, 1, "Actual skill") } };
        var native = new[] { new PartyEquipmentReading(2, "Black Tiger", false, actualGear) };

        var result = LobbyEquipmentResolver.Resolve("Black Tiger", townSkin, native);

        Assert.Equal(11, result.WeaponType);
        Assert.Equal(200, Assert.Single(result.Pieces).Id);
        Assert.Contains(result.ActiveSkills!, skill => skill.Name == "Actual skill");
    }

    [Fact]
    public void LobbyKeepsDecodedEquipmentWhenNoNativePlayerMatchExists()
    {
        var lobbyGear = new EquipmentReading(new[]
        {
            new EquipmentPiece("Tête", 100, "Lobby armor", null, Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>())
        });
        var result = LobbyEquipmentResolver.Resolve("Black Tiger", lobbyGear,
            new[] { new PartyEquipmentReading(1, "Other player", false, lobbyGear) });
        Assert.Equal(100, Assert.Single(result.Pieces).Id);
    }
}
