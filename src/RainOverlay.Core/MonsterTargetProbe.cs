namespace RainOverlay.Core;

using System;
using System.IO;

public static class MonsterTargetProbe
{
    private static readonly object Gate = new();
    private static readonly int?[] Previous = new int?[4];

    public static void Record(int slot, int id)
    {
        if (slot is < 0 or >= 4) return;
        lock (Gate)
        {
            if (Previous[slot] == id) return;
            Previous[slot] = id;
            try
            {
                string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MHFZ Overlay", "diagnostics");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, "monster-target-probe.log");
                File.AppendAllText(path, $"{DateTimeOffset.Now:O} slot={slot} id={id} displayable={MonsterTargetPolicy.IsDisplayable(id)}{Environment.NewLine}");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
