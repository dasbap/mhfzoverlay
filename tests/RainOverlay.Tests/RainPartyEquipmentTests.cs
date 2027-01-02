using System.Text;
using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class RainPartyEquipmentTests
{
    private const long Engine = 0x10000000;
    private const long Context = 0x40000000;
    private readonly Dictionary<long, byte[]> memory = new();

    public RainPartyEquipmentTests()
    {
        memory[Engine + 0xE7FFF3C] = BitConverter.GetBytes((uint)Context);
        memory[Context + 0x23F8] = new byte[] { 1 };
        for (int actor = 0; actor < 2; actor++)
        {
            long pointer = Engine + 0xDC6B750 + actor * 0x1050L;
            var header = new byte[0x12];
            header[0] = 1;
            header[3] = 3;
            BitConverter.GetBytes((ushort)actor).CopyTo(header, 12);
            memory[pointer] = header;
            var name = new byte[32];
            Encoding.UTF8.GetBytes(actor == 0 ? "Remote" : "Local").CopyTo(name, 0);
            memory[pointer + 0xB7C] = name;
            memory[Engine + 0xE6CCC20 + actor * 2L] = new byte[1];
            memory[pointer + 0xD05] = new byte[1];
            memory[pointer + 0x411] = new byte[1];
            var gear = new byte[0x70];
            Put(gear, 0x62, 16682);
            Put(gear, 0x22, actor == 0 ? 0x372C : 0x3527);
            Put(gear, 0x52, 0x3527);
            memory[pointer + 0x3A0] = gear;
        }
    }

    private static void Put(byte[] bytes, int offset, int value)
        => BitConverter.GetBytes((ushort)value).CopyTo(bytes, offset);

    private byte[]? Read(long address, int length)
        => memory.TryGetValue(address, out var bytes) && bytes.Length >= length
            ? bytes.Take(length).ToArray()
            : null;

    [Fact]
    public void ReadsStableEquipmentForEveryHumanNativeActorAndMarksLocalPlayer()
    {
        var members = RainEquipmentReader.ReadPartyKnownEngine(Read, Engine);
        Assert.Equal(2, members.Length);
        var remote = Assert.Single(members.Where(member => member.Name == "Remote"));
        var local = Assert.Single(members.Where(member => member.Name == "Local"));
        Assert.False(remote.IsLocal);
        Assert.True(local.IsLocal);
        Assert.Equal(0, remote.NativeActor);
        Assert.Equal(1, local.NativeActor);
        Assert.Contains(remote.Equipment.Pieces, piece => piece.Name == "Casquette Rocras ZP");
        Assert.Contains(local.Equipment.Pieces, piece => piece.Name == "Goruganosu Head Z");
        Assert.Contains(local.Equipment.Pieces, piece => piece.Name == "Manteau Alisha ZP");
    }

    [Fact]
    public void KeepsUnknownNonZeroArmorIdsVisibleForNativeActors()
    {
        long pointer = Engine + 0xDC6B750;
        var gear = memory[pointer + 0x3A0].ToArray();
        Put(gear, 0x32, 0x7ABC);
        memory[pointer + 0x3A0] = gear;
        var members = RainEquipmentReader.ReadPartyKnownEngine(Read, Engine);
        var remote = Assert.Single(members.Where(member => member.Name == "Remote"));
        var chest = Assert.Single(remote.Equipment.Pieces.Where(piece => piece.Slot == "Torse"));
        Assert.Equal(0x7ABC, chest.Id);
        Assert.Equal("ID 0x7ABC", chest.Name);
    }
    [Fact]
    public void NonHumanActorsAreNotPresentedAsPlayerEquipment()
    {
        long pointer = Engine + 0xDC6B750;
        memory[pointer + 0xD05] = new byte[] { 1 };
        var members = RainEquipmentReader.ReadPartyKnownEngine(Read, Engine);
        Assert.DoesNotContain(members, member => member.NativeActor == 0);
    }
    [Fact]
    public void ReadsAllSixEquipmentRecordsFromSerializedLobbyEntry()
    {
        var entry = new byte[0x19C];
        entry[0x17] = 3;
        var gear = new byte[0x70];
        Put(gear, 0x62, 16682); gear[0x64] = 50;
        Put(gear, 0x02, 0x3061); Put(gear, 0x22, 0x372C); Put(gear, 0x26, 15071);
        Put(gear, 0x32, 0x32B9); Put(gear, 0x42, 0x3390); Put(gear, 0x52, 0x339A);
        foreach (var marker in new[] { (0x88, 6), (0x94, 0), (0xAC, 2), (0xB8, 3), (0xC4, 4), (0xD0, 5) })
        {
            entry[marker.Item1] = 1;
            entry[marker.Item1 + 1] = (byte)marker.Item2;
        }
        foreach (var part in new[] { (0x8A, 0x62), (0x96, 0x02), (0xAE, 0x22), (0xBA, 0x32), (0xC6, 0x42), (0xD2, 0x52) })
            Array.Copy(gear, part.Item2, entry, part.Item1, 10);

        Put(entry, 0xF8, 13889); Put(entry, 0xFA, 16251);
        var result = Assert.IsType<EquipmentReading>(RainEquipmentReader.ReadLobbyEntry(entry));
        Assert.Equal(3, result.WeaponType);
        Assert.Equal(8, result.Pieces.Length);
        Assert.Equal(16682, result.Pieces[0].Id);
        Assert.Equal(50, result.Pieces[0].Level);
        Assert.Equal(0x372C, result.Pieces.Single(piece => piece.Slot == "Tête").Id);
        Assert.Equal(15071, Assert.Single(result.Pieces.Single(piece => piece.Slot == "Tête").Decorations).Id);
        Assert.Equal(0x3061, result.Pieces.Single(piece => piece.Slot == "Jambes").Id);
        Assert.Equal(13889, result.Pieces.Single(piece => piece.Slot == "Cuff 1").Id);
        Assert.Equal(16251, result.Pieces.Single(piece => piece.Slot == "Cuff 2").Id);
        entry[0xAC] = 0; Put(entry, 0xAE, 0);
        var partial = Assert.IsType<EquipmentReading>(RainEquipmentReader.ReadLobbyEntry(entry));
        Assert.DoesNotContain(partial.Pieces, piece => piece.Slot == "T\u00EAte");
    }

    [Fact]
    public void RejectsLobbyEntriesWithInvalidEquipmentRecordMarkers()
    {
        var entry = new byte[0x19C];
        Assert.Null(RainEquipmentReader.ReadLobbyEntry(entry));
    }

    [Fact]
    public void PublicPartyReaderAttemptsValidatedLegacyOffsetsOnUnknownEngineBuilds()
    {
        var members = RainEquipmentReader.ReadParty(Read, Engine);
        Assert.Equal(2, members.Length);
        Assert.Contains(members, member => member.Name == "Remote");
        Assert.Contains(members, member => member.Name == "Local");
    }
}
