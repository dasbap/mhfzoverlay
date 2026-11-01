using System.Windows;

namespace RainOverlay.App;
public partial class ControlsWindow : Window
{
    private bool shutdown;
    public ControlsWindow()
    {
        InitializeComponent();
        Title = $"RainOverlay {BuildInfo.Version} — Configuration";
        BuildVersionLabel.Text = $"Configuration · {BuildInfo.FullVersion}";
        Closing += (_, e) => { if (!shutdown) { e.Cancel = true; Hide(); } };
    }
    public void Shutdown() { shutdown = true; Close(); }
}
