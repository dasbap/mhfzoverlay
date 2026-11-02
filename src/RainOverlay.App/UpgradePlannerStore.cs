using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RainOverlay.App;

internal sealed record UpgradeSelection(int? FromLevel, string? TargetKey, int? TargetLevel, bool Included)
{
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; init; }
}
internal sealed record UpgradePreferences(Dictionary<string, UpgradeSelection> Selections)
{
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; init; }
}
internal sealed class UpgradePlannerStore
{
    private readonly string path;
    internal UpgradePlannerStore(string? path = null) => this.path = path ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RainOverlay", "upgrade-plan-v1.json");
    public UpgradePreferences Load()
    {
        foreach (var candidate in new[] { path, path + ".bak" })
            try
            {
                var preferences = JsonSerializer.Deserialize<UpgradePreferences>(File.ReadAllText(candidate));
                if (preferences?.Selections != null) return preferences;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return new(new());
    }
    public void Save(UpgradePreferences preferences)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(preferences, new JsonSerializerOptions { WriteIndented = true }));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
