namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;
using System.Security.Cryptography;

public static class MemoryModuleResolver
{
    public const uint HgeImageSize = 0x0F11C000;
    // Fingerprints of seven independent 64-byte blocks, compared with the running
    // Rain engine and legacy mhfo-hd.dll (SHA256 CBFCAFB7...044E82).
    // This profile deliberately rejects relocated/changed code until revalidated.
    private static readonly Dictionary<int, string> HgeSignatures = new ()
    {
        [0x1000] = "7396B455991A34AA720E4B2C4666876A64DCFCBD15EA770AAB7677F5D7CD43EE",
        [0x10000] = "0BD533617732A3089A0AB2655F6027E9AD28A62476996F20B1F8DC7E7101E807",
        [0x100000] = "B1099BA5029CAE694DA9E59C5A5A832AD641F0B1B651D9FE763F3B6D1F9F0893",
        [0x500000] = "023501A8FD1E6C10CB592207462DABA24A873509ED669E24E3C67A1FEF75823A",
        [0xA00000] = "00BFAC1096353F23BBF6B495D48D693D2706246976D59C2D707B85782EBE509A",
        [0x1500000] = "03F9E73C11884662B362C383A454F236E12B3A7ACDE3F179D919C4C334DD6DE6",
        [0x15B1DA7] = "D89398BFBB2105CC8C411B5528BCCE609EE0C81197D76DA49FA19A7946663182",
    };

    public static long? FindRainHgeEngine(ReadOnlyProcessMemory memory)
    {
        long? match = null;
        foreach (var candidate in memory.AllocationBases())
        {
            if (!IsKnownHgeEngine(memory.Read, candidate))
                continue;
            if (match.HasValue)
                throw new InvalidOperationException("Multiple compatible engine images found. Refusing ambiguous memory reads.");
            match = candidate;
        }

        return match;
    }

    public static bool IsKnownHgeEngine(Func<long, int, byte[]?> read, long candidate)
    {
        var header = read(candidate, 4096);
        if (header == null || header[0] != 'M' || header[1] != 'Z')
            return false;
        int pe = BitConverter.ToInt32(header, 60);
        if (pe < 64 || pe > header.Length - 256 || BitConverter.ToUInt32(header, pe) != 0x4550
            || BitConverter.ToUInt16(header, pe + 4) != 0x14C
            || BitConverter.ToUInt16(header, pe + 24) != 0x10B
            || BitConverter.ToUInt32(header, pe + 24 + 56) != HgeImageSize
            || BitConverter.ToUInt32(header, pe + 24 + 16) != 0x015B1DA7)
            return false;
        foreach (var signature in HgeSignatures)
        {
            var bytes = read(candidate + signature.Key, 64);
            if (bytes == null || Convert.ToHexString(SHA256.HashData(bytes)) != signature.Value)
                return false;
        }

        return true;
    }
}
