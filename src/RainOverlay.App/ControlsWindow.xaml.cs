using System.Windows;
using RainOverlay.Core;

namespace RainOverlay.App;
public partial class ControlsWindow : Window
{
    private bool shutdown;
    private ElementalDefenseRow[] defenseRows = Array.Empty<ElementalDefenseRow>();
    public ControlsWindow()
    {
        InitializeComponent();
        Title = $"RainOverlay {BuildInfo.Version} — Configuration";
        BuildVersionLabel.Text = $"Configuration · {BuildInfo.FullVersion}";
        Closing += (_, e) => { if (!shutdown) { e.Cancel = true; Hide(); } };
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized) { Hide(); WindowState = WindowState.Normal; }
        };
    }
    public void UpdateGroup(OverlaySnapshot snapshot)
    {
        var rows = ElementalDefenseTable.From(snapshot);
        if (!defenseRows.SequenceEqual(rows))
        {
            defenseRows = rows;
            GroupDefenseGrid.ItemsSource = rows;
        }
        GroupDefenseGrid.Visibility = rows.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
    public void Shutdown() { shutdown = true; Close(); }
}
