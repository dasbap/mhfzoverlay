using System;
using System.Diagnostics;
using System.Linq;

namespace MHFZ_Overlay.Services;

public static class GameProcess
{
    private static readonly string[] Names = { "mhf", "client" };

    public static Process? Find()
    {
        return Names.SelectMany(Process.GetProcessesByName).FirstOrDefault();
    }

    public static Process[] GetProcesses()
    {
        return Names.SelectMany(Process.GetProcessesByName).ToArray();
    }

    public static int GetId() => Find()?.Id ?? 0;

    public static GameMemoryProfile DetectMemoryProfile(Process process)
    {
        var names = process.Modules.Cast<ProcessModule>()
            .Select(module => module.ModuleName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (names.Contains("mhfo-hd.dll"))
            return new GameMemoryProfile("mhfo-hd.dll", true, true);
        if (names.Contains("mhfo.dll"))
            return new GameMemoryProfile("mhfo.dll", false, true);
        if (names.Contains("client.dll"))
            return new GameMemoryProfile("client.dll", false, false);

        return new GameMemoryProfile(null, false, false);
    }
}

public sealed record GameMemoryProfile(string? ModuleName, bool IsHighGradeEdition, bool LegacyOffsetsValidated);
