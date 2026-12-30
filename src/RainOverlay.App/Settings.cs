using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RainOverlay.App;
public sealed record WidgetPosition(double Left, double Top);

public sealed record Settings(double Left = 60, double Top = 60, double Opacity = .92,
    bool ShowParty = true, bool ShowDamage = true, int Interval = 50,
    bool ShowFloatingDamage = true, double FloatingX = .62, double FloatingY = .42, double FloatingFontSize = 24,
    bool CheckUpdatesOnStartup = true,
    WidgetPosition[]? MonsterPositions = null, bool CompactCombat = true, bool ShowMonsterParts = true)
{
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; init; }
    internal static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RainOverlay");
    internal static string FilePath => Path.Combine(Folder, "settings-v1.json");
    internal Settings Clamp()
    {
        double left = double.IsFinite(Left) ? Math.Clamp(Left, -32768, 32768) : 60;
        double top = double.IsFinite(Top) ? Math.Clamp(Top, -32768, 32768) : 60;
        var positions = Enumerable.Range(0, 4).Select(i =>
        {
            var value = MonsterPositions != null && i < MonsterPositions.Length ? MonsterPositions[i] : null;
            return new WidgetPosition(
                value != null && double.IsFinite(value.Left) ? Math.Clamp(value.Left, -32768, 32768) : left + 520,
                value != null && double.IsFinite(value.Top) ? Math.Clamp(value.Top, -32768, 32768) : top + i * 135);
        }).ToArray();
        return this with { Left = left, Top = top, MonsterPositions = positions,
            Opacity = double.IsFinite(Opacity) ? Math.Clamp(Opacity, .8, 1) : .92,
            Interval = Math.Clamp(Interval, 40, 100),
            FloatingX = double.IsFinite(FloatingX) ? Math.Clamp(FloatingX, 0, 1) : .62,
            FloatingY = double.IsFinite(FloatingY) ? Math.Clamp(FloatingY, 0, 1) : .42,
            FloatingFontSize = double.IsFinite(FloatingFontSize) ? Math.Clamp(FloatingFontSize, 18, 28) : 24 };
    }
    public static Settings Load() => new SettingsStore(Folder).Load();
    public void Save(string? version = null) => new SettingsStore(Folder).Save(this, version);
}
