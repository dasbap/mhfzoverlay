namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public sealed record RainLobbyMember(int Index, string Name, byte[]? Entry = null);

public sealed record RainLobbyReading(long TableAddress, RainLobbyMember[] Members);

public static class RainLobbyReader
{
    public const int EntryStride = 0x19C;
    private const int NameLength = 32;
    private const int MaximumMembers = 128;
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    private static readonly Encoding Japanese = CodePagesEncodingProvider.Instance.GetEncoding(
        932, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!;

    public static RainLobbyReading? Read(ReadOnlyProcessMemory memory, Func<long, int, byte[]?> rawRead, long engine)
    {
        byte[]? ReadMemory(long address, int length) => MemoryReadGuard.Read(rawRead, address, length);
        var native = Enumerable.Range(0, 4).Select(actor => RainPartyReader.Read(ReadMemory, engine, actor)).ToArray();
        if (native.Any(member => member == null || string.IsNullOrWhiteSpace(member.Name))) return null;
        var expected = native.Select(member => member!.Name).ToArray();
        var needles = Encodings(expected[0]).Distinct(ByteArrayComparer.Instance).ToArray();
        long? table = null;
        foreach (var region in memory.ReadableRegions())
        {
            long end = Math.Min(0x100000000L, region.BaseAddress + region.Size);
            for (long cursor = region.BaseAddress; cursor < end && table == null; cursor += 0x40000)
            {
                int count = (int)Math.Min(0x40000, end - cursor);
                var block = memory.Read(cursor, count);
                if (block == null) continue;
                foreach (var needle in needles)
                {
                    int offset = 0;
                    while ((offset = IndexOf(block, needle, offset)) >= 0)
                    {
                        long candidate = cursor + offset;
                        if (ValidateTable(ReadMemory, candidate, expected))
                        {
                            table = candidate;
                            break;
                        }
                        offset++;
                    }
                    if (table.HasValue) break;
                }
            }
            if (table.HasValue) break;
        }
        return table.HasValue ? ReadAt(ReadMemory, engine, table.Value) : null;
    }

    public static RainLobbyReading? ReadAt(Func<long, int, byte[]?> rawRead, long engine, long table)
    {
        byte[]? Read(long address, int length) => MemoryReadGuard.Read(rawRead, address, length);
        var native = Enumerable.Range(0, 4).Select(actor => RainPartyReader.Read(Read, engine, actor)).ToArray();
        if (native.Any(member => member == null || string.IsNullOrWhiteSpace(member.Name))) return null;
        var expected = native.Select(member => member!.Name).ToArray();
        if (!ValidateTable(Read, table, expected)) return null;
        var members = new List<RainLobbyMember>();
        int emptyRun = 0;
        for (int index = 0; index < MaximumMembers; index++)
        {
            var entry = Read(table + index * (long)EntryStride, EntryStride);
            if (entry == null) return null;
            string? name = Decode(entry.AsSpan(0, NameLength).ToArray());
            if (string.IsNullOrWhiteSpace(name))
            {
                emptyRun++;
                if (emptyRun >= 4 && members.Count >= 4) break;
                continue;
            }
            emptyRun = 0;
            members.Add(new(index, name, entry));
        }
        foreach (var member in members)
        {
            var after = Read(table + member.Index * (long)EntryStride, EntryStride);
            if (after == null || member.Entry == null || !member.Entry.SequenceEqual(after)) return null;
        }
        if (!ValidateTable(Read, table, expected)) return null;
        return new(table, members.ToArray());
    }

    public static int? FindCommonFieldOffset(Func<long, int, byte[]?> rawRead, long engine,
        long table, int actorOffset, int length)
    {
        if (length <= 0 || length > EntryStride) return null;
        byte[]? Read(long address, int count) => MemoryReadGuard.Read(rawRead, address, count);
        HashSet<int>? common = null;
        for (int actor = 0; actor < 4; actor++)
        {
            var native = Read(engine + 0xDC6B750 + actor * 0x1050L + actorOffset, length);
            var entry = Read(table + actor * (long)EntryStride, EntryStride);
            if (native == null || entry == null || native.All(value => value == 0)) return null;
            var matches = new HashSet<int>();
            for (int offset = 0; offset <= EntryStride - length; offset++)
                if (entry.AsSpan(offset, length).SequenceEqual(native)) matches.Add(offset);
            if (common == null) common = matches;
            else common.IntersectWith(matches);
            if (common.Count == 0) return null;
        }
        return common is { Count: 1 } ? common.Single() : null;
    }

    internal static bool ValidateTable(Func<long, int, byte[]?> read, long table, string[] expected)
    {
        if (expected.Length != 4) return false;
        for (int index = 0; index < 4; index++)
        {
            var bytes = MemoryReadGuard.Read(read, table + index * (long)EntryStride, NameLength);
            var name = bytes == null ? null : Decode(bytes);
            if (!string.Equals(name, expected[index], StringComparison.Ordinal)) return false;
        }
        return true;
    }

    internal static string? Decode(byte[] bytes)
    {
        int end = Array.IndexOf(bytes, (byte)0);
        if (end < 0) end = bytes.Length;
        if (end == 0) return null;
        try { return Utf8.GetString(bytes, 0, end).Trim(); }
        catch (DecoderFallbackException)
        {
            try { return Japanese.GetString(bytes, 0, end).Trim(); }
            catch (DecoderFallbackException) { return null; }
        }
    }

    private static byte[][] Encodings(string value)
    {
        var result = new List<byte[]> { Utf8.GetBytes(value + "\0") };
        try { result.Add(Japanese.GetBytes(value + "\0")); }
        catch (EncoderFallbackException) { }
        return result.ToArray();
    }

    private static int IndexOf(byte[] source, byte[] value, int start)
    {
        if (value.Length == 0 || source.Length - value.Length < start) return -1;
        for (int i = start; i <= source.Length - value.Length; i++)
        {
            int j = 0;
            while (j < value.Length && source[i + j] == value[j]) j++;
            if (j == value.Length) return i;
        }
        return -1;
    }

    private sealed class ByteArrayComparer : IEqualityComparer<byte[]>
    {
        public static readonly ByteArrayComparer Instance = new();
        public bool Equals(byte[]? x, byte[]? y) => x != null && y != null && x.SequenceEqual(y);
        public int GetHashCode(byte[] obj)
        {
            var hash = new HashCode();
            foreach (byte value in obj) hash.Add(value);
            return hash.ToHashCode();
        }
    }
}
