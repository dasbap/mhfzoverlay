using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class EquipmentTests
{
    private const long Engine = 0x10000000, Actor = Engine + 0xDC6B750, Context = 0x40000000;
    private readonly Dictionary<long, byte[]> memory = new();
    public EquipmentTests()
    {
        memory[Engine + 0xE7FFF3C] = BitConverter.GetBytes((uint)Context);
        memory[Context + 0x23F8] = new byte[] { 0 };
        var header = new byte[0x12]; header[0] = 1; header[3] = 3;
        memory[Actor] = header;
        memory[Engine + 0xDC6BF48] = BitConverter.GetBytes((ushort)1);
        memory[Engine + 0xEBEE53C] = new byte[2]; // city is supported
        var gear = new byte[0x70];
        Put(gear, 0x62, 16682); Put(gear, 0x22, 11923); Put(gear, 0x26, 15071);
        memory[Actor + 0x3A0] = gear;
        var sigil = new byte[12]; Put(sigil, 0, 1); Put(sigil, 6, 13);
        memory[Engine + 0xE830E14] = sigil;
    }
    private static void Put(byte[] block, int offset, ushort value) => BitConverter.GetBytes(value).CopyTo(block, offset);
    private byte[]? Read(long address, int length) => memory.TryGetValue(address, out var block) ? block.ToArray() : null;
    private EquipmentReading? ReadGear() => RainEquipmentReader.ReadKnownEngine(Read, Engine);

    [Fact]
    public void CityLoadoutUsesOriginalNamesAndDoesNotInventArmorLevels()
    {
        var pieces = Assert.IsType<EquipmentReading>(ReadGear()).Pieces;
        Assert.Equal("Anol Lance \"Wunsch\"", pieces[0].Name);
        Assert.Null(pieces[0].Level);
        Assert.Equal("Heaume Hyujikiki F", pieces[1].Name);
        Assert.Null(pieces[1].Level);
        Assert.Empty(pieces[1].Sigils);
        Assert.Equal("Extreme Ravi BM GX2", Assert.Single(pieces[1].Decorations).Name);
    }
    [Fact]
    public void CityLoadoutRemainsReadableWhenQuestAndAreaAreZero()
    {
        memory[Engine + 0xDC6BF48] = BitConverter.GetBytes((ushort)0);
        memory[Engine + 0xEBEE53C] = BitConverter.GetBytes((ushort)0);
        var result = Assert.IsType<EquipmentReading>(ReadGear());
        Assert.Equal("Anol Lance \"Wunsch\"", result.Pieces[0].Name);
        Assert.Null(result.Statistics!.Health);
        Assert.Null(result.Statistics.Stamina);
    }

    [Fact]
    public void GLevelIsWeaponOnlyAndUnsupportedValuesStayHidden()
    {
        memory[Actor + 0x3A0][0x64] = 50;
        Assert.Equal(50, ReadGear()!.Pieces[0].Level);
        Assert.Null(ReadGear()!.Pieces[1].Level);
        memory[Actor + 0x3A0][0x64] = 255;
        Assert.Null(ReadGear()!.Pieces[0].Level);
    }
    [Fact]
    public void UnstableCuffsAreHiddenWithoutDiscardingStableEquipment()
    {
        memory[Engine + 0xDC6C482] = BitConverter.GetBytes(15071);
        Assert.Equal("Cuff 1", ReadGear()!.Pieces.Last().Slot);
        int reads = 0;
        var result = RainEquipmentReader.ReadKnownEngine((address, size) =>
        {
            var bytes = Read(address, size);
            if (address == Engine + 0xDC6C482 && ++reads > 1) bytes![0]++;
            return bytes;
        }, Engine);
        Assert.DoesNotContain(result!.Pieces, p => p.Slot.StartsWith("Cuff"));
    }
    [Fact]
    public void UnknownEngineNeverReachesEquipmentBlock()
    {
        bool touched = false;
        Assert.Null(RainEquipmentReader.Read((address, size) => { touched |= address == Actor + 0x3A0; return null; }, Engine));
        Assert.False(touched);
    }
    [Theory]
    [InlineData(0xE7FFF3C)] [InlineData(0xDC6BF48)] [InlineData(0xEBEE53C)]
    [InlineData(0xDC6B750)] [InlineData(0xDC6BAF0)]
    public void PartialRequiredBlocksAreRejected(long offset)
    {
        var block = memory[Engine + offset]; memory[Engine + offset] = block.Take(block.Length - 1).ToArray();
        Assert.Null(ReadGear());
    }
    [Fact]
    public void NullContextAndOtherLocalSlotsDoNotShowActorZeroGear()
    {
        memory[Engine + 0xE7FFF3C] = new byte[4]; Assert.Null(ReadGear());
        memory[Engine + 0xE7FFF3C] = BitConverter.GetBytes((uint)Context);
        memory[Context + 0x23F8] = new byte[] { 1 }; Assert.Null(ReadGear());
    }
    [Fact]
    public void GearChangingDuringReadIsDiscarded()
    {
        int reads = 0;
        Assert.Null(RainEquipmentReader.ReadKnownEngine((address, size) =>
        {
            var bytes = Read(address, size);
            if (address == Actor + 0x3A0 && ++reads > 1) bytes![0x62]++;
            return bytes;
        }, Engine));
    }
    [Fact]
    public void TornSigilDoesNotInvalidateStableArmorOrPublishStaleEffects()
    {
        int reads = 0;
        var result = RainEquipmentReader.ReadKnownEngine((address, size) =>
        {
            var bytes = Read(address, size);
            if (address == Engine + 0xE830E14 && ++reads > 1) bytes![6]++;
            return bytes;
        }, Engine);
        Assert.NotNull(result); Assert.Empty(result.Pieces[0].Sigils);
    }
    [Fact]
    public void MissingSigilsAreHiddenAndUnknownNamesStayUnavailable()
    {
        memory.Remove(Engine + 0xE830E14);
        Assert.Empty(ReadGear()!.Pieces[0].Sigils);
        Assert.Null(GearCatalog.Find("ArmorHead", 65535));
        Assert.Null(GearCatalog.Find("Missing", 1));
        Put(memory[Actor + 0x3A0], 0x62, 65535);
        var withoutWeapon = Assert.IsType<EquipmentReading>(ReadGear());
        Assert.DoesNotContain(withoutWeapon.Pieces, piece => piece.Slot == "Arme");
        Assert.Contains(withoutWeapon.Pieces, piece => piece.Slot == "T\u00EAte");
    }
    [Fact]
    public void MenuMonitorStopsAcquisitionAndClearsPreviousLoadoutOnFailure()
    {
        int reads = 0;
        var monitor = new EquipmentMonitor(() => ++reads == 1 ? new(Array.Empty<EquipmentPiece>()) : null);
        Assert.Null(monitor.Poll(0, false)); Assert.Equal(0, reads);
        Assert.NotNull(monitor.Poll(10, true)); Assert.NotNull(monitor.Poll(509, true)); Assert.Equal(1, reads);
        Assert.Null(monitor.Poll(510, true)); Assert.Equal(2, reads);
        Assert.Null(monitor.Poll(511, false)); Assert.Null(monitor.Poll(512, true)); Assert.Equal(3, reads);
    }

    [Theory]
    [InlineData(125, "AoE Attack")] [InlineData(126, "AoE Element")]
    [InlineData(127, "AoE Affinity")] [InlineData(128, "AoE Status")]
    [InlineData(129, "AoE Stun")] [InlineData(130, "AoE Healing")]
    [InlineData(131, "AoE All Resistance")]
    public void AreaEffectsAreReadFromTheRemainingWeaponSocket(ushort id, string name)
    {
        // Two decorations leave one sigil record: this must not depend on three free sockets.
        var gear = memory[Actor + 0x3A0]; Put(gear, 0x66, 15071); Put(gear, 0x68, 15071);
        var sigil = memory[Engine + 0xE830E14]; Put(sigil, 0, id); Put(sigil, 6, 6);
        var effect = Assert.Single(Assert.Single(ReadGear()!.Pieces[0].Sigils).Effects);
        Assert.Equal(name, effect.Name); Assert.Equal(6, effect.Value);
        Assert.Equal(2, ReadGear()!.Pieces[0].Decorations.Length);
    }

    [Fact]
    public void OathAreaEffectsKeepTheirIndependentNativeValues()
    {
        // Synthetic values; only the user's all-resistance +6 was reported, not the other rolls.
        var sigil = memory[Engine + 0xE830E14];
        Put(sigil, 0, 129); Put(sigil, 2, 128); Put(sigil, 4, 131);
        Put(sigil, 6, 3); Put(sigil, 8, 4); Put(sigil, 10, 6);
        Assert.Equal(new[] { new SigilEffect("AoE Stun", 3), new SigilEffect("AoE Status", 4),
            new SigilEffect("AoE All Resistance", 6) }, Assert.Single(ReadGear()!.Pieces[0].Sigils).Effects);
        memory.Remove(Engine + 0xE830E14);
        Assert.Empty(ReadGear()!.Pieces[0].Sigils);
    }

    [Fact]
    public void AreaEffectsDoNotRelaxUnknownValueOrPartialReadGuards()
    {
        var sigil = memory[Engine + 0xE830E14];
        Put(sigil, 0, 132); Assert.Empty(ReadGear()!.Pieces[0].Sigils);
        Put(sigil, 0, 131); Put(sigil, 6, 256); Assert.Empty(ReadGear()!.Pieces[0].Sigils);
        Put(sigil, 6, 6); memory[Engine + 0xE830E14] = sigil.Take(11).ToArray();
        Assert.Empty(ReadGear()!.Pieces[0].Sigils);
    }

    [Fact]
    public void AreaEffectsCanCoexistWithOrdinarySigils()
    {
        var sigil = new byte[12]; Put(sigil, 0, 131); Put(sigil, 6, 6);
        memory[Engine + 0xE830E20] = sigil;
        var sigils = ReadGear()!.Pieces[0].Sigils;
        Assert.Equal(2, sigils.Length);
        Assert.Equal(13, Assert.Single(sigils[0].Effects).Value);
        Assert.Equal(new SigilEffect("AoE All Resistance", 6), Assert.Single(sigils[1].Effects));
    }
}
