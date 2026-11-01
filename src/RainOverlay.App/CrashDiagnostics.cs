using System.IO;

namespace RainOverlay.App;

internal static class CrashDiagnostics
{
    internal static string Summary(Exception exception) => exception.GetBaseException().Message;

    internal static string Format(Exception exception, string version, DateTimeOffset time)
        => $"RainOverlay {version}\nUTC: {time:O}\nProcess architecture: {(Environment.Is64BitProcess ? "x64" : "x86")}\n\n{exception}\n";

    internal static string? TryWrite(Exception exception, string version)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            string folder = Path.GetDirectoryName(Settings.FilePath)!;
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, $"crash-{now:yyyyMMdd-HHmmss-fff}-{Environment.ProcessId}.log");
            File.WriteAllText(path, Format(exception, version, now));
            return path;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null; // Diagnostics must not hide the original failure or create a second dialog loop.
        }
    }
}
