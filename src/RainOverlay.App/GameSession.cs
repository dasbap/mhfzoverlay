using System.ComponentModel;
using System.Diagnostics;
using MHFZ_Overlay.Services.Memory;
using RainOverlay.Core;

namespace RainOverlay.App;
internal sealed class GameSession : IDisposable
{
    private ReadOnlyProcessMemory? memory;
    private Process? process;
    private Telemetry? telemetry;
    public bool Connected => memory != null;
    public GameViewport? ForegroundViewport() => process == null ? null : GameViewport.Read(process.Id);

    public OverlaySnapshot Connect()
    {
        Dispose();
        var found = new[] { "client", "mhf" }.SelectMany(Process.GetProcessesByName).ToArray();
        if (found.Length != 1)
        {
            foreach (var p in found) p.Dispose();
            return OverlaySnapshot.Empty(found.Length == 0 ? "Jeu absent. Aucune relance automatique."
                : "Plusieurs clients détectés. Connexion refusée pour éviter toute ambiguïté.");
        }
        process = found[0];
        try
        {
            memory = new ReadOnlyProcessMemory(process.Id);
            long? engine = MemoryModuleResolver.FindRainHgeEngine(memory);
            if (!engine.HasValue) { Dispose(); return OverlaySnapshot.Empty("Moteur non reconnu. Aucune lecture de données."); }
            telemetry = new Telemetry(memory.Read, engine.Value);
            return Poll();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or OverflowException)
        {
            Dispose();
            return OverlaySnapshot.Empty("Connexion refusée : " + ex.Message + " Aucun essai avec élévation.");
        }
    }
    public OverlaySnapshot Poll()
    {
        try
        {
            if (process == null || process.HasExited) { Dispose(); return OverlaySnapshot.Empty("Jeu fermé. Lecture arrêtée."); }
            var snapshot = telemetry!.Poll(Environment.TickCount64);
            if (snapshot.Status.StartsWith("Moteur inconnu", StringComparison.Ordinal)) Dispose();
            return snapshot;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or OverflowException)
        {
            Dispose(); return OverlaySnapshot.Empty("Lecture interrompue : " + ex.Message);
        }
    }
    public void Dispose()
    {
        telemetry = null; memory?.Dispose(); memory = null; process?.Dispose(); process = null;
    }
}
