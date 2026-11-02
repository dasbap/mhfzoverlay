using System.Text.Json;
using RainOverlay.App;
using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class UpgradePersistenceTests
{
    [Fact]
    public void SeveralComparisonsPersistWithoutChangingObservedEquipmentAndPreserveFutureFields()
    {
        string folder = Path.Combine(Path.GetTempPath(), "RainUpgradeTest-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "upgrade-plan-v1.json");
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(path, "{\"Selections\":{\"Tête:11923\":{\"FromLevel\":1,\"TargetKey\":\"h2E94\",\"TargetLevel\":7,\"Included\":true,\"FutureChoice\":42}},\"FutureRoot\":true}");
            var store = new UpgradePlannerStore(path);
            var preferences = store.Load();
            preferences.Selections["Arme:16682"] = new(1, "3412B", 1, true);
            store.Save(preferences);
            var loaded = new UpgradePlannerStore(path).Load();
            Assert.Equal(2, loaded.Selections.Count); Assert.Equal(7, loaded.Selections["Tête:11923"].TargetLevel);
            Assert.True(loaded.Extra!["FutureRoot"].GetBoolean());
            Assert.Equal(42, loaded.Selections["Tête:11923"].Extra!["FutureChoice"].GetInt32());
            Assert.True(File.Exists(path + ".bak"));
            using var json = JsonDocument.Parse(File.ReadAllText(path));
            Assert.False(json.RootElement.TryGetProperty("CurrentHealth", out _));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }
    [Fact]
    public void CorruptPreferencesCanUseTheBackupWithoutOverwritingEitherFileOnLoad()
    {
        string folder = Path.Combine(Path.GetTempPath(), "RainUpgradeTest-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "upgrade-plan-v1.json");
        try
        {
            Directory.CreateDirectory(folder); File.WriteAllText(path, "broken");
            File.WriteAllText(path + ".bak", "{\"Selections\":{\"Arme:16682\":{\"FromLevel\":1,\"TargetKey\":\"3412B\",\"TargetLevel\":1,\"Included\":true}}}");
            Assert.Single(new UpgradePlannerStore(path).Load().Selections);
            Assert.Equal("broken", File.ReadAllText(path));
            Assert.Contains("3412B", File.ReadAllText(path + ".bak"));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }
    [Fact]
    public void LegIconUsesTheExplicitlyProvidedFeriasTileAndUnknownRarityHasNoInventedColor()
    {
        Assert.Equal(74, FeriasAppearance.ArmorIcon("Jambes"));
        Assert.Equal(77, FeriasAppearance.ArmorIcon("Torse"));
        Assert.Equal("#68ECEC", FeriasAppearance.RarityColor(10));
        Assert.Null(FeriasAppearance.RarityColor(null)); Assert.Null(FeriasAppearance.RarityColor(99));
    }
}
