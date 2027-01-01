using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class CharacterReadingTests
{
    private const long Engine = 0x10000000;
    private readonly Dictionary<long, byte[]> blocks = new();
    private static byte[] Words(params ushort[] values) => values.SelectMany(BitConverter.GetBytes).ToArray();
    private byte[]? Read(long address, int count) => blocks.TryGetValue(address - Engine, out var value) ? value.ToArray() : null;
    private EquipmentReading ReadSheet(Func<long, int, byte[]?>? read = null)
        => RainCharacterReader.Enrich(new(Array.Empty<EquipmentPiece>()), read ?? Read, Engine, true);

    [Fact]
    public void TownDoesNotPublishCombatHealthOrStaminaButRetainsObservedNativeAttack()
    {
        blocks[0xDC6BEF8] = Words(2600, 1006);
        blocks[0xE7FE178] = Words(0); blocks[0xDC6BF4C] = Words(0);
        bool combatRead = false;
        blocks[0xE7FE4F0] = Words(1423);
        var stats = RainCharacterReader.Enrich(new(Array.Empty<EquipmentPiece>()) { WeaponType = 3 }, (address, count) =>
        {
            combatRead |= address == Engine + 0xE7FE178 || address == Engine + 0xDC6BF4C;
            return Read(address, count);
        }, Engine, false).Statistics!;
        Assert.False(combatRead); Assert.Equal(2600, stats.Defense);
        Assert.Equal(1006, stats.TrueAttack); Assert.Equal(2313, stats.DisplayedAttack);
        Assert.Equal(1423, stats.Attack); Assert.Null(stats.Health); Assert.Null(stats.Stamina);
    }
    [Fact]
    public void DefenseAndAttackAreNativeTotalsWithoutAddingSkillOrDecorationBonuses()
    {
        blocks[0xDC6BEF8] = Words(2100, 700);
        blocks[0xE7FE4F0] = Words(1610);
        blocks[0xE7FE178] = Words(150);
        blocks[0xDC6BF4C] = Words(125);
        var stats = ReadSheet().Statistics!;
        Assert.Equal(2100, stats.Defense); Assert.Equal(1610, stats.Attack);
        Assert.Equal(700, stats.TrueAttack); Assert.Equal(150, stats.Health); Assert.Equal(125, stats.Stamina);
    }
    [Fact]
    public void PartialAndChangingStatisticsDisappearIndependently()
    {
        blocks[0xDC6BEF8] = Words(2100, 700);
        blocks[0xE7FE4F0] = new byte[] { 1 };
        blocks[0xE7FE178] = Words(150);
        int healthReads = 0;
        var stats = ReadSheet((address, count) =>
        {
            var value = Read(address, count);
            if (address == Engine + 0xE7FE178 && ++healthReads > 1) value![0]--;
            return value;
        }).Statistics!;
        Assert.Equal(2100, stats.Defense); Assert.Null(stats.Attack); Assert.Null(stats.Health);
    }
    [Fact]
    public void UnavailableTotalsStayNullWhileObservedZeroHealthAndStaminaRemainValid()
    {
        blocks[0xDC6BEF8] = Words(0, ushort.MaxValue);
        blocks[0xE7FE178] = Words(0); blocks[0xDC6BF4C] = Words(0);
        var stats = ReadSheet().Statistics!;
        Assert.Null(stats.Defense); Assert.Null(stats.TrueAttack); Assert.Null(stats.Attack);
        Assert.Equal(0, stats.Health); Assert.Equal(0, stats.Stamina);
        Assert.Null(ReadSheet().ActiveSkills); Assert.Null(ReadSheet().ZenithSkills);
        blocks[0xE7FE178] = Words(ushort.MaxValue); blocks[0xDC6BF4C] = Words(ushort.MaxValue);
        Assert.Null(ReadSheet().Statistics!.Health); Assert.Null(ReadSheet().Statistics!.Stamina);
    }
    [Theory]
    [InlineData(float.NaN)] [InlineData(float.PositiveInfinity)] [InlineData(1001)]
    public void InvalidResistancesAreNeverPublished(float invalid)
    {
        blocks[0xDC6BEF8] = Words(2100, 700);
        blocks[0xDC6C360] = new[] { 10f, -20f, invalid, 0f, 30f }.SelectMany(BitConverter.GetBytes).ToArray();
        Assert.Null(ReadSheet().Statistics!.Resistances);
    }
    [Fact]
    public void SignedResistancesRequireStablePositiveDefense()
    {
        blocks[0xDC6C360] = new[] { 10f, -20f, 0f, 0f, 30f }.SelectMany(BitConverter.GetBytes).ToArray();
        Assert.Null(ReadSheet().Statistics!.Resistances);
        blocks[0xDC6BEF8] = Words(2100, 700);
        Assert.Equal(new[] { 10f, -20f, 0f, 0f, 30f }, ReadSheet().Statistics!.Resistances);
    }
    [Fact]
    public void PartialSkillListDoesNotBecomeAnEmptyOrGuessedList()
    {
        blocks[0xDC6C31C] = new byte[37];
        Assert.Null(ReadSheet().ActiveSkills);
        blocks[0xDC6C31C] = new byte[38];
        Assert.Empty(ReadSheet().ActiveSkills!);
    }
    [Fact]
    public void UnknownClassOrMissingNativeAttackNeverUsesBaseWeaponAttackAsTheCharacterTotal()
    {
        Assert.Null(WeaponAttackDisplay.FromTrueAttack(null, 3));
        Assert.Null(WeaponAttackDisplay.FromTrueAttack(0, 3));
        Assert.Null(WeaponAttackDisplay.FromTrueAttack(65535, 3));
        Assert.Null(WeaponAttackDisplay.FromTrueAttack(1006, null));
        Assert.Null(WeaponAttackDisplay.FromTrueAttack(1006, 255));
        blocks[0xE7FE4F0] = Words(1423);
        Assert.Equal(1423, ReadSheet().Statistics!.Attack);
        Assert.Null(ReadSheet().Statistics!.DisplayedAttack);
    }
    [Fact]
    public void NativeActiveSkillsMatchTheProvidedRainSheetWithoutComputingPointsOrBoosts()
    {
        var ids = new ushort[19];
        new ushort[] { 524, 404, 521, 512, 455, 520, 516, 514, 501, 499, 489 }.CopyTo(ids, 0);
        blocks[0xDC6C31C] = Words(ids);
        Assert.Equal(new[] { "Strong Attack+6", "Reflect+3", "Point Breakthrough", "Fortification+2",
            "Charge Attack UP+1", "Ceaseless", "Rush", "Obscurity", "Solid Determination",
            "Crit Conversion", "Vigorous" }, ReadSheet().ActiveSkills!.Select(s => s.Name));
        Assert.All(ReadSheet().ActiveSkills!, skill => Assert.False(string.IsNullOrWhiteSpace(skill.Description), skill.Name));
    }
    [Fact]
    public void ActiveAndZenithSkillsExposeTheirDescriptions()
    {
        Assert.Contains("attack power", SkillDescriptionCatalog.Find("Strong Attack+6")!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("affinity", SkillDescriptionCatalog.Find("Crit Conversion")!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("skill slots", SkillDescriptionCatalog.Find("Skill Slots Up+1", true)!, StringComparison.OrdinalIgnoreCase);
        var activeIds = new ushort[19]; activeIds[0] = 524;
        blocks[0xDC6C31C] = Words(activeIds);
        Assert.Contains("attack power", ReadSheet().ActiveSkills!.Single().Description!, StringComparison.OrdinalIgnoreCase);
    }
    [Fact]
    public void UnknownSkillIdsAreOmittedAndAutomaticSourcesFollowTheOriginalOffsets()
    {
        var active = new ushort[19]; active[0] = 1; active[1] = ushort.MaxValue;
        blocks[0xDC6C31C] = Words(active);
        var automatic = new ushort[7]; automatic[0] = 1; automatic[6] = 1;
        blocks[0xDC6C346] = Words(automatic);
        var reading = ReadSheet();
        Assert.Equal(1, Assert.Single(reading.ActiveSkills!).Id);
        Assert.Equal(new[] { "Arme", "Jambes" }, reading.AutomaticSkills!.Select(s => s.Source));
    }
    [Theory]
    [InlineData(0xDC6C31C, 38)] [InlineData(0xDC6C346, 14)] [InlineData(0xDCD1DC8, 14)]
    public void TornSkillBlocksAreUnavailable(long offset, int length)
    {
        blocks[offset] = new byte[length]; int reads = 0;
        var reading = ReadSheet((address, count) =>
        {
            var value = Read(address, count);
            if (address == Engine + offset && ++reads > 1) value![0]++;
            return value;
        });
        Assert.Null(offset == 0xDC6C31C ? reading.ActiveSkills : offset == 0xDC6C346 ? reading.AutomaticSkills : reading.ZenithSkills);
    }
    [Theory]
    [InlineData("Tête", "Hyujikiki ZF Helm", "ZF")]
    [InlineData("Taille", "Hyujikiki Z Coil", "Z")]
    [InlineData("Torse", "Bogabado ZY Mail", "ZY")]
    [InlineData("Cuff 1", "Wind Res Up SZ", null)]
    [InlineData("Arme", "Unknown Zapper", null)]
    public void ZenithSymbolUsesExactCatalogTokenWithoutInventingRarity(string slot, string name, string? expected)
        => Assert.Equal(expected, EquipmentAppearance.ZenithLabel(new(slot, 1, name, null, Array.Empty<EquipmentDecoration>(), Array.Empty<EquipmentSigil>())));
}
