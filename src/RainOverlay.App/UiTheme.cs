using System.Windows;
using System.Windows.Media;

namespace RainOverlay.App;
internal static class UiTheme
{
    public static SolidColorBrush Brush(string key) => (SolidColorBrush)Application.Current.FindResource(key);
    public static SolidColorBrush HudBackground(double opacity)
    {
        Color panel = Brush("PanelBrush").Color;
        var brush = new SolidColorBrush(Color.FromArgb((byte)Math.Round(opacity * 255), panel.R, panel.G, panel.B));
        brush.Freeze();
        return brush;
    }
}
