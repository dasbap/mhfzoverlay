using System;
using System.Diagnostics;
using System.Linq;
using MHFZ_Overlay.Services.Memory;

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

        if (process.ProcessName.Equals("client", StringComparison.OrdinalIgnoreCase))
        {
            using var memory = new ReadOnlyProcessMemory(process.Id);
            var engineBase = MemoryModuleResolver.FindRainHgeEngine(memory);
            if (engineBase.HasValue)
                return new GameMemoryProfile(null, true, true, true, engineBase.Value);
            return new GameMemoryProfile(null, false, false, true);
        }

        return new GameMemoryProfile(null, false, false);
    }
}

public sealed record GameMemoryProfile(string? ModuleName, bool IsHighGradeEdition, bool LegacyOffsetsValidated,
    bool IsRainFrontier = false, long EngineBaseAddress = 0);
