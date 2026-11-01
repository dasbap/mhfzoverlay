using System.Globalization;
using System.Xml.Linq;
using RainOverlay.App;
using Xunit;

namespace RainOverlay.Tests;
public class ThemeContrastTests
{
    private static readonly XDocument Theme = XDocument.Load(typeof(ThemeContrastTests).Assembly.GetManifestResourceStream("RainOverlay.Readable.xaml")!);
    private static readonly XNamespace Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static (double R, double G, double B) Color(string key)
    {
        string hex = Theme.Root!.Elements(Presentation + "SolidColorBrush").Single(e => (string?)e.Attribute(Xaml + "Key") == key).Attribute("Color")!.Value;
        return (int.Parse(hex.Substring(1, 2), NumberStyles.HexNumber), int.Parse(hex.Substring(3, 2), NumberStyles.HexNumber), int.Parse(hex.Substring(5, 2), NumberStyles.HexNumber));
    }
    private static double Luminance((double R, double G, double B) color)
    {
        static double Linear(double channel) { channel /= 255; return channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4); }
        return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
    }
    private static double Ratio((double R, double G, double B) a, (double R, double G, double B) b)
    {
        double x = Luminance(a), y = Luminance(b);
        return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
    }

    [Theory]
    [InlineData("BaseBrush")] [InlineData("PanelBrush")] [InlineData("ControlBrush")]
    [InlineData("HoverBrush")] [InlineData("SelectedBrush")]
    public void TextRemainsReadableAcrossMenuStates(string background)
    {
        foreach (string foreground in new[] { "TextBrush", "SecondaryTextBrush", "MutedTextBrush" })
            Assert.True(Ratio(Color(foreground), Color(background)) >= 4.5, $"Insufficient contrast: {foreground} on {background}");
    }
    [Fact]
    public void AccentButtonUsesDarkInkWithSufficientContrast()
        => Assert.True(Ratio(Color("AccentInkBrush"), Color("AccentBrush")) >= 4.5);

    [Theory]
    [InlineData("TextBrush")] [InlineData("SecondaryTextBrush")] [InlineData("MutedTextBrush")]
    [InlineData("Player1Brush")] [InlineData("Player2Brush")] [InlineData("Player3Brush")] [InlineData("Player4Brush")]
    [InlineData("LossBrush")] [InlineData("AccentBrush")]
    public void HudTextSurvivesABrightSceneAtMinimumBackgroundOpacity(string foreground)
    {
        double opacity = new Settings(Opacity: .1).Clamp().Opacity;
        var panel = Color("PanelBrush");
        var whiteScene = (R: opacity * panel.R + (1 - opacity) * 255,
            G: opacity * panel.G + (1 - opacity) * 255, B: opacity * panel.B + (1 - opacity) * 255);
        double contrast = Ratio(Color(foreground), whiteScene);
        Assert.True(contrast >= 4.5, $"{foreground} contrast is only {contrast:0.00} over a bright scene");
    }
}
