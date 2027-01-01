namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;
using System.Security.Cryptography;

public static class MemoryModuleResolver
{
    public const uint HgeImageSize = 0x0F11C000;
    // Fingerprints of seven independent 64-byte blocks, compared with the running
    // Rain engine and legacy mhfo-hd.dll (SHA256 CBFCAFB7...044E82).
    // The Rain entry redirect below is the only accepted change to these blocks.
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

    public static (long Address, bool Verified)? FindEngineCandidate(ReadOnlyProcessMemory memory)
    {
        long? verified = null;
        long? experimental = null;
        foreach (long candidate in memory.AllocationBases())
        {
            if (IsKnownHgeEngine(memory.Read, candidate))
            {
                if (verified.HasValue) throw new InvalidOperationException("Multiple compatible engine images found.");
                verified = candidate;
                continue;
            }
            if (!IsPlausibleUpdatedHgeEngine(memory.Read, candidate)) continue;
            if (experimental.HasValue) throw new InvalidOperationException("Several unknown large game images found; refusing ambiguous memory reads.");
            experimental = candidate;
        }
        return verified.HasValue ? (verified.Value, true) : experimental.HasValue ? (experimental.Value, false) : null;
    }

    public static bool IsPlausibleUpdatedHgeEngine(Func<long, int, byte[]?> read, long candidate)
    {
        var header = MemoryReadGuard.Read(read, candidate, 4096);
        if (header == null || header[0] != 'M' || header[1] != 'Z') return false;
        int pe = BitConverter.ToInt32(header, 60);
        if (pe < 64 || pe > 3840 || BitConverter.ToUInt32(header, pe) != 0x4550
            || BitConverter.ToUInt16(header, pe + 4) != 0x14C
            || BitConverter.ToUInt16(header, pe + 24) != 0x10B) return false;
        uint imageSize = BitConverter.ToUInt32(header, pe + 24 + 56);
        uint entryPoint = BitConverter.ToUInt32(header, pe + 24 + 16);
        return imageSize >= 0x0E000000 && imageSize <= 0x20000000
            && entryPoint >= 0x1000 && entryPoint < imageSize;
    }
    public static bool IsKnownHgeEngine(Func<long, int, byte[]?> read, long candidate)
    {
        var rawRead = read;
        read = (a, n) => MemoryReadGuard.Read(rawRead, a, n);
        var header = read(candidate, 4096);
        if (header == null || header.Length != 4096 || header[0] != 'M' || header[1] != 'Z')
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
            if (bytes == null || bytes.Length != 64)
                return false;
            if (Convert.ToHexString(SHA256.HashData(bytes)) != signature.Value
                && (signature.Key != 0x1000 || !IsKnownRainEntryRedirect(read, candidate, bytes)))
                return false;
        }

        return true;
    }

    public static string Diagnose(ReadOnlyProcessMemory memory)
    {
        int allocations = 0, mz = 0, peCount = 0;
        var findings = new List<string>();
        foreach (long address in memory.AllocationBases())
        {
            allocations++;
            var h = MemoryReadGuard.Read(memory.Read, address, 4096);
            if (h == null || h[0] != 'M' || h[1] != 'Z') continue;
            mz++;
            int pe = BitConverter.ToInt32(h, 60);
            if (pe < 64 || pe > 3840 || BitConverter.ToUInt32(h, pe) != 0x4550) continue;
            peCount++;
            var issues = new List<string>();
            uint machine = BitConverter.ToUInt16(h, pe + 4);
            uint magic = BitConverter.ToUInt16(h, pe + 24);
            uint size = BitConverter.ToUInt32(h, pe + 80);
            uint entry = BitConverter.ToUInt32(h, pe + 40);
            if (machine != 0x14C) issues.Add($"architecture=0x{machine:X}");
            if (magic != 0x10B) issues.Add($"format=0x{magic:X}");
            if (size != HgeImageSize) issues.Add($"taille=0x{size:X}");
            if (entry != 0x015B1DA7) issues.Add($"entry=0x{entry:X}");
            foreach (var sig in HgeSignatures)
            {
                var bytes = MemoryReadGuard.Read(memory.Read, address + sig.Key, 64);
                if (sig.Key != 0x1000 && (bytes == null || Convert.ToHexString(SHA256.HashData(bytes)) != sig.Value))
                    issues.Add($"signature 0x{sig.Key:X} différente/illisible");
            }
            var entryCode = MemoryReadGuard.Read(memory.Read, address + 0x1000, 64);
            if (entryCode == null || !IsKnownRainEntryRedirect(memory.Read, address, entryCode))
                issues.Add("Rain gateway non reconnu");
            if (findings.Count < 6) findings.Add($"0x{address:X}: " + (issues.Count == 0 ? "empreinte proche" : string.Join(", ", issues)));
        }
        return $"Diagnostic : {allocations} allocations, {mz} MZ, {peCount} PE. " + (findings.Count == 0 ? "Aucune image PE candidate." : string.Join(" | ", findings));
    }
    private static bool IsKnownRainEntryRedirect(Func<long, int, byte[]?> read, long engine, byte[] entry)
    {
        // Rain redirects this entry into its loader; three exact gateway builds are recognized.
        // Require the exact jump/padding shape and a 128-byte fingerprint
        // of the destination. The other six engine
        // signatures and PE metadata must still match; arbitrary hooks fail.
        if (entry[0] != 0xE9) return false;
        for (int i = 5; i < entry.Length; i++)
            if (entry[i] != 0xCC) return false;

        uint destination = unchecked((uint)(engine + 0x1005) + (uint)BitConverter.ToInt32(entry, 1));
        var gateway = MemoryReadGuard.Read(read, destination, 128);
        if (gateway == null) return false;
        string fingerprint = Convert.ToHexString(SHA256.HashData(gateway));
        return fingerprint == "14C6945676125957175AACF281BB0338A0345490D1597A688A4E051B59AE1D0E"
            || fingerprint == "7FAD05D548F74DBC806CF6D6EF2823731B5D18D86E242B9174010E7C48E5206D"
            || fingerprint == "567DAAA310B76577988300E34C1F77FD1E49EBF5A2A8F9B2C3F54A7210385DC6";
    }
}

