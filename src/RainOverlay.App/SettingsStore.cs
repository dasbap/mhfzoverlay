using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace RainOverlay.App;

/// <summary>Version-independent preferences, retaining fields that old builds discard.</summary>
internal sealed class SettingsStore
{
    private readonly string folder;
    private string Legacy => Path.Combine(folder, "settings-v1.json");
    private string Master => Path.Combine(folder, "preferences-v1.json");
    public SettingsStore(string folder) => this.folder = folder;
    private static JsonObject? Read(string path)
    {
        try { return JsonNode.Parse(File.ReadAllText(path)) as JsonObject; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }
    private JsonObject Merge()
    {
        var master = Read(Master) ?? Read(Master + ".bak");
        var legacy = Read(Legacy) ?? (master == null ? Read(Legacy + ".bak") : null);
        master ??= new JsonObject();
        if (legacy != null) foreach (var pair in legacy) master[pair.Key] = pair.Value?.DeepClone();
        return master;
    }
    public Settings Load()
    {
        try { return (Merge().Deserialize<Settings>() ?? new Settings()).Clamp(); }
        catch (JsonException) { return new Settings().Clamp(); }
    }
    public void Save(Settings settings, string? version = null)
    {
        var merged = Merge();
        var values = JsonSerializer.SerializeToNode(settings.Clamp())!.AsObject();
        foreach (var pair in values) merged[pair.Key] = pair.Value?.DeepClone();
        string json = merged.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(folder);
        // Legacy first: if interrupted, its newer values still overlay the master on next load.
        Write(Legacy, json);
        Write(Master, json);
        if (version != null && Regex.IsMatch(version, @"^\d+\.\d+\.\d+(?:-[A-Za-z0-9.-]+)?$"))
        {
            string history = Path.Combine(folder, "settings-history");
            Directory.CreateDirectory(history);
            Write(Path.Combine(history, version + ".json"), json);
        }
    }
    private static void Write(string path, string json)
    {
        if (File.Exists(path) && Read(path) != null) File.Copy(path, path + ".bak", true);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, json);
        File.Move(temporary, path, true);
    }
}
