using System.Threading;
using System.Windows;

namespace RainOverlay.App;
public partial class App : Application
{
    private Mutex? instance;
    private bool owns;
    protected override void OnStartup(StartupEventArgs e)
    {
        // Application-specific mutex, no enumeration/termination of other overlays.
        instance = new Mutex(true, @"Local\RainOverlay.05483909-7D79-4DF0-A3C6-305988CD470B", out owns);
        if (!owns) { MessageBox.Show("RainOverlay est déjà ouvert."); Shutdown(); return; }
        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            string? log = CrashDiagnostics.TryWrite(args.Exception, BuildInfo.FullVersion);
            MessageBox.Show($"Erreur de RainOverlay {BuildInfo.Version}. Fermeture sans relance automatique.\n\n" +
                CrashDiagnostics.Summary(args.Exception) +
                (log == null ? "\n\nLe journal n'a pas pu être enregistré." : $"\n\nDiagnostic complet : {log}"),
                "RainOverlay — Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        };
        base.OnStartup(e);
    }
    protected override void OnExit(ExitEventArgs e)
    {
        if (owns) instance?.ReleaseMutex();
        instance?.Dispose();
        base.OnExit(e);
    }
}
