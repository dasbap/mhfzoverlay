using System.Windows;

namespace RainOverlay.App;
public partial class ControlsWindow : Window
{
    private bool shutdown;
    public ControlsWindow()
    {
        InitializeComponent();
        Closing += (_, e) => { if (!shutdown) { e.Cancel = true; Hide(); } };
    }
    public void Shutdown() { shutdown = true; Close(); }
}
