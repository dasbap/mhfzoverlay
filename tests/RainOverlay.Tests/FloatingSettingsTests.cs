using System.Text.Json;
using RainOverlay.App;
using Xunit;

namespace RainOverlay.Tests;
public class FloatingSettingsTests
{
    [Fact]
    public void ExistingSettingsKeepTheirValuesAndReceiveNewDefaults()
    {
        var settings = JsonSerializer.Deserialize<Settings>(
            @"{""Left"":120,""Top"":80,""Opacity"":0.75,""ShowParty"":false,""ShowDamage"":false,""Interval"":100}")!;
        Assert.Equal(120, settings.Left); Assert.Equal(.75, settings.Opacity);
        Assert.False(settings.ShowParty); Assert.False(settings.ShowDamage);
        Assert.True(settings.ShowFloatingDamage); Assert.Equal(.62, settings.FloatingX);
        Assert.Equal(.42, settings.FloatingY); Assert.Equal(24, settings.FloatingFontSize);
    }
    [Fact]
    public void CorruptPositionsAndOversizedTextCannotCoverTheScreen()
    {
        var settings = new Settings(FloatingX: double.NaN, FloatingY: double.PositiveInfinity,
            FloatingFontSize: 1000).Clamp();
        Assert.Equal(.62, settings.FloatingX); Assert.Equal(.42, settings.FloatingY);
        Assert.Equal(28, settings.FloatingFontSize);
        settings = new Settings(FloatingX: -10, FloatingY: 10, FloatingFontSize: 0).Clamp();
        Assert.Equal(0, settings.FloatingX); Assert.Equal(1, settings.FloatingY);
        Assert.Equal(18, settings.FloatingFontSize);
    }
}
