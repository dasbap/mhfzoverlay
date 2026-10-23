namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Globalization;
using global::Memory;

/// <summary>Translates module-relative addresses once, preserving pointer chains.</summary>
public sealed class GameMemoryReader
{
    private readonly Mem memory;
    private readonly GameMemoryProfile? profile;

    public GameMemoryReader(Mem memory, GameMemoryProfile? profile)
    {
        this.memory = memory;
        this.profile = profile;
    }

    public string Resolve(string address)
    {
        if (this.profile is not { IsRainFrontier: true, LegacyOffsetsValidated: true } p)
            return address;
        const string prefix = "mhfo-hd.dll+";
        if (!address.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return address;
        int comma = address.IndexOf(',');
        var offset = address.Substring(prefix.Length, (comma < 0 ? address.Length : comma) - prefix.Length);
        return (p.EngineBaseAddress + long.Parse(offset, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToString("X", CultureInfo.InvariantCulture)
            + (comma < 0 ? string.Empty : address.Substring(comma));
    }

    private string ResolveForRead(string address)
    {
        const string rootPrefix = "mhfo-hd.dll+";
        if (this.profile is { IsRainFrontier: true, LegacyOffsetsValidated: true } p
            && address.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            int comma = address.IndexOf(',');
            if (comma > 0 && long.TryParse(address.Substring(rootPrefix.Length, comma - rootPrefix.Length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var root)
                && root == 0xE37DD38)
            {
                var entity = HgeMonsterHealthReader.FindEntity((location, count) => this.memory.ReadBytes(location.ToString("X", CultureInfo.InvariantCulture), count), p.EngineBaseAddress, root, 0);
                if (entity == null) return "0";
                int nextComma = address.IndexOf(',', comma + 1);
                var offset = address.Substring(comma + 1, (nextComma < 0 ? address.Length : nextComma) - comma - 1);
                return (entity.Value + long.Parse(offset, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToString("X", CultureInfo.InvariantCulture)
                    + (nextComma < 0 ? string.Empty : address.Substring(nextComma));
            }
        }

        return this.Resolve(address);
    }

    public int Read2Byte(string address) => this.memory.Read2Byte(this.ResolveForRead(address));

    public int ReadByte(string address) => this.memory.ReadByte(this.ResolveForRead(address));

    public int ReadInt(string address) => this.memory.ReadInt(this.ResolveForRead(address));

    public float ReadFloat(string address, string file = "", bool round = true) => this.memory.ReadFloat(this.ResolveForRead(address), file, round);
}
