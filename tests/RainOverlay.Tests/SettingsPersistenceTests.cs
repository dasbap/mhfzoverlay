using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using RainOverlay.App;
using Xunit;

namespace RainOverlay.Tests;
public class SettingsPersistenceTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "RainOverlay.Tests", Guid.NewGuid().ToString("N"));
    private SettingsStore Store => new(folder);
    private string Legacy => Path.Combine(folder, "settings-v1.json");
    private string Master => Path.Combine(folder, "preferences-v1.json");
    public SettingsPersistenceTests() => Directory.CreateDirectory(folder);

    [Fact]
    public void PositionsAndSettingsSurviveClosingAndReloading()
    {
        var positions = new[] { new WidgetPosition(50, 60), new WidgetPosition(500, 40), new WidgetPosition(-900, 400), new WidgetPosition(800, 700) };
        Store.Save(new Settings(ShowParty: false, Interval: 100, MonsterPositions: positions), "0.1.6");
        var loaded = Store.Load();
        Assert.Equal(positions, loaded.MonsterPositions);
        Assert.False(loaded.ShowParty); Assert.Equal(100, loaded.Interval);
        Assert.True(File.Exists(Path.Combine(folder, "settings-history", "0.1.6.json")));
    }
    [Fact]
    public void RoundTripThroughAnOldVersionRetainsFieldsItDoesNotKnow()
    {
        var current = new Settings(FloatingX: .81, MonsterPositions: new[] { new WidgetPosition(777, 333) }).Clamp();
        Store.Save(current, "0.1.6");
        // An old build rewrites only its known fields when exiting.
        File.WriteAllText(Legacy, "{\"Left\":123,\"Top\":456,\"ShowDamage\":false}");
        var returned = Store.Load();
        Assert.Equal(123, returned.Left); Assert.Equal(456, returned.Top);
        Assert.False(returned.ShowDamage);
        Assert.Equal(.81, returned.FloatingX);
        Assert.Equal(new WidgetPosition(777, 333), returned.MonsterPositions![0]);
        Store.Save(returned, "0.1.6");
        Assert.Equal(new WidgetPosition(777, 333), Store.Load().MonsterPositions![0]);
    }
    [Fact]
    public void UnknownFuturePreferencesSurviveALoadSaveCycle()
    {
        File.WriteAllText(Master, "{\"FutureLayout\":{\"enabled\":true,\"scale\":1.5},\"Left\":50}");
        File.WriteAllText(Legacy, "{\"Left\":80}");
        var loaded = Store.Load();
        Assert.True(loaded.Extra!["FutureLayout"].GetProperty("enabled").GetBoolean());
        Store.Save(loaded with { ShowParty = false }, "0.1.6");
        var document = JsonNode.Parse(File.ReadAllText(Master))!;
        Assert.Equal(1.5, document["FutureLayout"]!["scale"]!.GetValue<double>());
    }
    [Fact]
    public void CorruptLegacyFileDoesNotOverrideAValidMasterWithAnOlderBackup()
    {
        Store.Save(new Settings(Left: 10), "0.1.6");
        Store.Save(new Settings(Left: 20), "0.1.6");
        File.WriteAllText(Legacy, "broken");
        Assert.Equal(20, Store.Load().Left);
    }
    [Fact]
    public void BothCorruptFilesRecoverTheLastValidBackup()
    {
        Store.Save(new Settings(Left: 10), "0.1.6");
        Store.Save(new Settings(Left: 20), "0.1.6");
        File.WriteAllText(Master, "broken"); File.WriteAllText(Legacy, "broken");
        Assert.Equal(10, Store.Load().Left);
    }
    [Fact]
    public void HistoryForThePreviousVersionIsNotReplacedByTheNextVersion()
    {
        Store.Save(new Settings(Left: 10), "0.1.6");
        Store.Save(new Settings(Left: 20), "0.1.7");
        var older = JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path.Combine(folder, "settings-history", "0.1.6.json")))!;
        Assert.Equal(10, older.Left); Assert.Equal(20, Store.Load().Left);
    }
    [Fact]
    public void InvalidAndMissingCoordinatesAreReplacedWithoutInventingHealthData()
    {
        var settings = new Settings(Left: -1200, Top: 40, MonsterPositions: new[] { new WidgetPosition(double.NaN, double.PositiveInfinity) }).Clamp();
        Assert.Equal(4, settings.MonsterPositions!.Length);
        Assert.Equal(new WidgetPosition(-680, 40), settings.MonsterPositions[0]);
        Assert.Equal(new WidgetPosition(-680, 445), settings.MonsterPositions[3]);
    }
    [Fact]
    public void StartupUpdateCheckPreferenceSurvivesReloading()
    {
        Store.Save(new Settings(CheckUpdatesOnStartup: false), "0.1.21");
        Assert.False(Store.Load().CheckUpdatesOnStartup);
        Store.Save(Store.Load() with { CheckUpdatesOnStartup = true }, "0.1.21");
        Assert.True(Store.Load().CheckUpdatesOnStartup);
    }    public void Dispose()
    {
        string root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "RainOverlay.Tests")) + Path.DirectorySeparatorChar;
        string target = Path.GetFullPath(folder);
        if (target.StartsWith(root, StringComparison.OrdinalIgnoreCase) && Directory.Exists(target)) Directory.Delete(target, true);
    }
}
