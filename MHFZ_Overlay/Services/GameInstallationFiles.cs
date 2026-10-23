namespace MHFZ_Overlay.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

/// <summary>File identities for logging, independent of legacy SQL column names.</summary>
public static class GameInstallationFiles
{
    public sealed record Hashes(string MainEngine, string HighGradeEngine, string Executable);

    public static Hashes GetHashes(string directory)
    {
        if (File.Exists(Path.Combine(directory, "client.exe")))
            return new Hashes(Hash(Path.Combine(directory, "client.dll")), string.Empty, Hash(Path.Combine(directory, "client.exe")));
        return new Hashes(OptionalHash(Path.Combine(directory, "mhfo.dll")),
            OptionalHash(Path.Combine(directory, "mhfo-hd.dll")), Hash(Path.Combine(directory, "mhf.exe")));
    }

    public static List<string> RequiredFiles(string directory)
    {
        var result = new List<string>();
        foreach (var file in new[] { "mhfdat.bin", "mhfinf.bin", "mhfemd.bin", "mhfsqd.bin" })
            result.Add(Path.Combine(directory, "dat", file));
        bool rain = File.Exists(Path.Combine(directory, "client.exe"));
        result.Add(Path.Combine(directory, rain ? "client.exe" : "mhf.exe"));
        result.Add(Path.Combine(directory, rain ? "client.dll" : File.Exists(Path.Combine(directory, "mhfo-hd.dll")) ? "mhfo-hd.dll" : "mhfo.dll"));
        return result;
    }

    private static string OptionalHash(string path) => File.Exists(path) ? Hash(path) : string.Empty;

    private static string Hash(string path)
    {
        using var file = File.OpenRead(path);
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(file));
    }
}
