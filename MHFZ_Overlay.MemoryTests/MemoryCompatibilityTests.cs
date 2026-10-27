namespace MHFZ_Overlay.MemoryTests;

using System;
using System.Collections.Generic;
using Memory;
using MHFZ_Overlay.Services;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class MemoryCompatibilityTests
{
    [Theory]
    [InlineData(0, "1DC6C276")]
    [InlineData(1, "1DC6D2C6")]
    [InlineData(2, "1DC6E316")]
    [InlineData(3, "1DC6F366")]
    public void PersonalStatsFollowTheLocalActorInsteadOfPartySlotZero(byte local, string expected)
    {
        byte[]? Read(long address, int count) => address == 0x1E7FFF3C
            ? BitConverter.GetBytes((uint)0x22000000)
            : address == 0x220023F8 ? new[] { local } : null;
        var reader = new GameMemoryReader(new Mem(), new GameMemoryProfile(null, true, true, true, 0x10000000), Read);
        Assert.Equal(expected, reader.ResolveForRead("mhfo-hd.dll+DC6C276"));
        Assert.Equal(expected + ",10", reader.ResolveForRead("mhfo-hd.dll+DC6C276,10"));
        Assert.Equal("1EBEE53C", reader.ResolveForRead("mhfo-hd.dll+EBEE53C"));
    }

    [Fact]
    public void MissingLocalActorCannotShowSomeoneElsesSharpness()
    {
        var reader = new GameMemoryReader(new Mem(), new GameMemoryProfile(null, true, true, true, 0x10000000), (a, n) => null);
        Assert.Equal("0", reader.ResolveForRead("mhfo-hd.dll+DC6C276"));
    }

    [Fact]
    public void ConfirmedMaximumSurvivesDamageAndDeathButResetsForNextFloor()
    {
        var sample = new StableHealthSample();
        Assert.False(sample.HasConfirmedValue);
        sample.Observe(8400, 0); sample.Observe(8400, 30);
        sample.Observe(6663, 40); sample.Observe(6663, 70);
        Assert.Equal(8400, sample.Maximum);
        sample.Observe(0, 80); sample.Observe(0, 110);
        Assert.Equal(0, sample.Value);
        Assert.Equal(8400, sample.Maximum);
        sample.Reset();
        Assert.False(sample.HasConfirmedValue);
        Assert.Equal(0, sample.Maximum);
        sample.Observe(7200, 120); sample.Observe(7200, 150);
        Assert.Equal(7200, sample.Maximum);
    }

    [Theory]
    [InlineData("E37DD38", 0xE37DD38, "348", "20000348")]
    [InlineData("E37DF18", 0xE37DF18, "348", "20000348")]
    [InlineData("0E37DF18", 0xE37DF18, "89C", "2000089C")]
    [InlineData("E37DF18", 0xE37DF18, "348,10", "20000348,10")]
    public void NormalAndRoadPointerReadsUseMonsterInsteadOfPlayer(string prefix, long root, string offsets, string expected)
    {
        const long engine = 0x10000000, player = 0x1DC6B750, monster = 0x20000000;
        var fields = new Dictionary<long, byte[]>
        {
            [engine + root] = BitConverter.GetBytes((uint)player),
            [engine + root + 0x50] = BitConverter.GetBytes((uint)monster),
            [monster] = new byte[] { 1, 1 },
            [monster + 12] = new byte[] { 0, 0 },
        };
        var reader = new GameMemoryReader(new Mem(), new GameMemoryProfile(null, true, true, true, engine),
            (address, count) => fields.TryGetValue(address, out var value) ? value : null);
        Assert.Equal(expected, reader.ResolveForRead("mhfo-hd.dll+" + prefix + "," + offsets));
        fields.Remove(engine + root + 0x50);
        Assert.Equal("0", reader.ResolveForRead("mhfo-hd.dll+" + prefix + "," + offsets));
    }

    [Theory]
    [InlineData("mhfo-hd.dll+E37DD38,348", "1E37DD38,348")]
    [InlineData("MHFO-HD.DLL+DC6BF48", "1DC6BF48")]
    [InlineData("mhfo-hd.dll+E37DD38,348,10", "1E37DD38,348,10")]
    [InlineData("0043C600", "0043C600")]
    public void RainResolvesBaseAndPreservesPointerChain(string address, string expected)
    {
        var profile = new GameMemoryProfile(null, true, true, true, 0x10000000);
        Assert.Equal(expected, new GameMemoryReader(new Mem(), profile).Resolve(address));
    }

    [Fact]
    public void LegacyKeepsOriginalModuleAddresses()
    {
        const string address = "mhfo.dll+60A3E58,348";
        Assert.Equal(address, new GameMemoryReader(new Mem(), new GameMemoryProfile("mhfo.dll", false, true)).Resolve(address));
    }

    [Fact]
    public void RejectsPlausiblePeHeaderWithoutKnownCode()
    {
        var header = new byte[4096];
        header[0] = (byte)'M'; header[1] = (byte)'Z';
        Put(header, 60, 128); Put(header, 128, 0x4550);
        header[132] = 0x4C; header[133] = 0x01;
        header[152] = 0x0B; header[153] = 0x01;
        Put(header, 152 + 56, 0x0F11C000);
        Put(header, 152 + 16, 0x015B1DA7);
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((address, count) => address == 0x10000000 ? header : new byte[count], 0x10000000));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10000)]
    [InlineData(65535)]
    public void HealthTransformMatchesHistoricalHookRegisterOperations(int health)
    {
        ushort key = 0xC539, salt = 0xA294, addressSalt = 0x5EC0;
        ushort mixed = (ushort)(health ^ (ushort)~key ^ salt ^ addressSalt);
        ushort encoded = (ushort)((mixed >> 11) | (mixed << 5));
        Assert.Equal(health, HgeHealthDecoder.Decode(encoded, key, salt, addressSalt));
    }

    [Fact]
    public void PlayerActorCannotBeUsedAsMonsterHealthOrPartSource()
    {
        const long engine = 0x10000000, player = 0x1DC6B750, monster = 0x20000000;
        var fields = new Dictionary<long, byte[]>
        {
            [engine + 0xE37DD38] = BitConverter.GetBytes((uint)player),
            [player] = new byte[] { 1, 1 },
            [player + 12] = new byte[] { 0, 0 },
            [engine + 0xE37DD38 + 0x50] = BitConverter.GetBytes((uint)monster),
            [monster] = new byte[] { 1, 1 },
            [monster + 12] = new byte[] { 0, 0 },
        };
        Assert.Equal(monster, HgeMonsterHealthReader.FindEntity((a, n) => fields.TryGetValue(a, out var value) ? value : null, engine, 0xE37DD38, 0));
        fields.Remove(engine + 0xE37DD38 + 0x50);
        Assert.Null(HgeMonsterHealthReader.FindEntity((a, n) => fields.TryGetValue(a, out var value) ? value : null, engine, 0xE37DD38, 0));
    }

    [Fact]
    public void RekeySpikeCannotBecomeConfirmedHealth()
    {
        var sample = new StableHealthSample();
        sample.Observe(17000, 0);
        Assert.Equal(17000, sample.Observe(17000, 30));
        Assert.Equal(17000, sample.Observe(58000, 40));
        Assert.Equal(17000, sample.Observe(14793, 50));
        Assert.Equal(14793, sample.Observe(14793, 80));
        Assert.Equal(14793, sample.Observe(null, 90));
        sample.Reset();
        Assert.Equal(0, sample.Value);
    }

    [Fact]
    public void ChangingEncryptionKeyRejectsTheSnapshot()
    {
        int keyReads = 0;
        byte[]? Read(long address, int count)
        {
            if (address == 0x1E37DD38) return BitConverter.GetBytes((uint)0x20000000);
            if (address == 0x20000000) return new byte[] { 1, 1 };
            if (address == 0x2000000C) return new byte[] { 0, 0 };
            if (address == 0x20000624) return BitConverter.GetBytes((ushort)36490);
            if (address == 0x1EDB768E) return BitConverter.GetBytes((ushort)(59878 + keyReads++));
            if (address == 0x11A422C4) return BitConverter.GetBytes((ushort)7341);
            return null;
        }
        Assert.Null(HgeMonsterHealthReader.Read(Read, 0x10000000, 0xE37DD38, 0));
    }

    [Fact]
    public void MovingPointerToSmallMonsterStillReadsLargeMonsterSlotZero()
    {
        const long engine = 0x10000000, first = 0x20000000;
        var fields = new Dictionary<long, byte[]>
        {
            [engine + 0xE37DD38] = BitConverter.GetBytes((uint)(first + 2 * 0xEF0)),
            [first + 2 * 0xEF0 + 12] = BitConverter.GetBytes((ushort)2),
            [first + 2 * 0xEF0] = new byte[] { 1, 1 },
            [first] = new byte[] { 1, 1 },
            [first + 12] = BitConverter.GetBytes((ushort)0),
            [first + 0x624] = BitConverter.GetBytes((ushort)36490),
            [engine + 0xEDB768E] = BitConverter.GetBytes((ushort)59878),
            [engine + 0x1A422C4] = BitConverter.GetBytes((ushort)7341),
        };
        Assert.Equal(0, HgeMonsterHealthReader.Read((address, count) => fields.TryGetValue(address, out var data) ? data : null, engine, 0xE37DD38, 0));
        // Zone unload clears the primary actor. A second active record still
        // references the correct entity array and must produce the same HP.
        fields[first + 2 * 0xEF0] = new byte[] { 0, 0 };
        fields[engine + 0xE37DD38 + 0x50] = BitConverter.GetBytes((uint)first);
        Assert.Equal(0, HgeMonsterHealthReader.Read((address, count) => fields.TryGetValue(address, out var data) ? data : null, engine, 0xE37DD38, 0));
        fields[first + 12] = BitConverter.GetBytes((ushort)3);
        Assert.Null(HgeMonsterHealthReader.Read((address, count) => fields.TryGetValue(address, out var data) ? data : null, engine, 0xE37DD38, 0));
    }

    [Fact]
    public void CapturedDeadVelocidromeDecodesToZero()
    {
        Assert.Equal(0, HgeHealthDecoder.Decode(36490, 59878, 7341, 0x5EC0));
    }

    [Fact]
    public void RejectsMalformedPeOffset()
    {
        var header = new byte[4096]; header[0] = (byte)'M'; header[1] = (byte)'Z';
        Put(header, 60, int.MaxValue);
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => header, 0x10000000));
    }

    private static void Put(byte[] bytes, int index, int value) => BitConverter.GetBytes(value).CopyTo(bytes, index);
}
