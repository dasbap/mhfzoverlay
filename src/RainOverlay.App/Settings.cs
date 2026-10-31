using System.IO;
using System.Text.Json;

namespace RainOverlay.App;
public sealed record Settings(double Left = 60, double Top = 60, double Opacity = .92,
    bool ShowParty = true, bool ShowDamage = true, int Interval = 50,
    bool ShowFloatingDamage = true, double FloatingX = .62, double FloatingY = .42, double FloatingFontSize = 24)
{
    internal static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RainOverlay", "settings-v1.json");
    internal Settings Clamp() => this with
    {
        Left = double.IsFinite(Left) ? Math.Clamp(Left, 0, 10000) : 60,
        Top = double.IsFinite(Top) ? Math.Clamp(Top, 0, 10000) : 60,
        Opacity = double.IsFinite(Opacity) ? Math.Clamp(Opacity, .3, 1) : .92,
        Interval = Math.Clamp(Interval, 40, 100),
        FloatingX = double.IsFinite(FloatingX) ? Math.Clamp(FloatingX, 0, 1) : .62,
        FloatingY = double.IsFinite(FloatingY) ? Math.Clamp(FloatingY, 0, 1) : .42,
        FloatingFontSize = double.IsFinite(FloatingFontSize) ? Math.Clamp(FloatingFontSize, 18, 28) : 24
    };
    public static Settings Load()
    {
        try { return (JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new()).Clamp(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temporary = FilePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(Clamp(), new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, FilePath, true);
    }
}
