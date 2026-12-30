using System.ComponentModel;
using System.Diagnostics;
using MHFZ_Overlay.Services.Memory;
using RainOverlay.Core;

namespace RainOverlay.App;
internal sealed class GameSession : IDisposable
{
    private readonly object gate = new();
    private ReadOnlyProcessMemory? memory;
    private Process? process;
    private SnapshotPump? pump;
    private int processId;
    private int equipmentRequested;
    public bool EquipmentRequested { set => Volatile.Write(ref equipmentRequested, value ? 1 : 0); }
    private OverlaySnapshot stopped = OverlaySnapshot.Empty("Lecture arrêtée.");
    public bool Connected => Volatile.Read(ref pump) != null;
    public GameViewport? ForegroundViewport()
    {
        int id = Volatile.Read(ref processId);
        return id == 0 ? null : GameViewport.Read(id);
    }
    public static string? CheckStartupCompatibility()
    {
        var found = new[] { "client", "mhf" }.SelectMany(Process.GetProcessesByName).ToArray();
        if (found.Length == 0) return null;
        if (found.Length != 1)
        {
            foreach (var detectedProcess in found) detectedProcess.Dispose();
            return "Plusieurs processus du jeu ont été détectés. Compatibilité non vérifiée ; connexion refusée.";
        }
        using var candidate = found[0];
        try
        {
            using var reader = new ReadOnlyProcessMemory(candidate.Id);
            long? engine = MemoryModuleResolver.FindRainHgeEngine(reader);
            return engine.HasValue
                ? $"Jeu détecté (PID {candidate.Id}) : moteur compatible. La connexion reste manuelle."
                : "Jeu détecté, moteur non reconnu. " + MemoryModuleResolver.Diagnose(reader);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or OverflowException)
        {
            return "Jeu détecté, mais la vérification de compatibilité a échoué : " + ex.Message;
        }
    }
    public OverlaySnapshot Connect()
    {
        lock (gate)
        {
            Disconnect("Lecture arrêtée.");
            var found = new[] { "client", "mhf" }.SelectMany(Process.GetProcessesByName).ToArray();
            if (found.Length != 1)
            {
                foreach (var candidate in found) candidate.Dispose();
                return Disconnect(found.Length == 0 ? "Jeu absent. Aucune relance automatique."
                    : "Plusieurs clients détectés. Connexion refusée pour éviter toute ambiguïté.");
            }
            process = found[0];
            try
            {
                memory = new ReadOnlyProcessMemory(process.Id);
                long? engine = MemoryModuleResolver.FindRainHgeEngine(memory);
                if (!engine.HasValue) return Disconnect("Moteur non reconnu. Aucune lecture de données. " + MemoryModuleResolver.Diagnose(memory));
                var owner = memory;
                var client = process;
                var telemetry = new Telemetry(owner.Read, engine.Value);
                var equipment = new EquipmentMonitor(() => RainEquipmentReader.Read(owner.Read, engine.Value));
                Volatile.Write(ref processId, client.Id);
                pump = new SnapshotPump(() =>
                {
                    lock (gate)
                    {
                        if (!ReferenceEquals(memory, owner)) return OverlaySnapshot.Empty("Session fermée.");
                        if (client.HasExited) return Disconnect("Jeu fermé. Lecture arrêtée.");
                        var snapshot = telemetry.Poll(Environment.TickCount64);
                        if (snapshot.Status.StartsWith("Moteur inconnu", StringComparison.Ordinal))
                            return Disconnect(snapshot.Status);
                        return snapshot with { Equipment = equipment.Poll(Environment.TickCount64, Volatile.Read(ref equipmentRequested) != 0) };
                    }
                }, ex =>
                {
                    lock (gate)
                        if (ReferenceEquals(memory, owner)) Disconnect("Lecture interrompue : " + ex.Message);
                });
                return OverlaySnapshot.Empty("Signatures vérifiées · démarrage de la lecture seule…");
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or OverflowException)
            {
                return Disconnect("Connexion refusée : " + ex.Message + " Aucun essai avec élévation.");
            }
        }
    }
    public OverlaySnapshot Poll() => Volatile.Read(ref pump)?.Latest ?? Volatile.Read(ref stopped);
    // Caller holds gate. Queued workers recheck their session before touching memory.
    private OverlaySnapshot Disconnect(string status)
    {
        var old = pump;
        Volatile.Write(ref pump, null);
        old?.Dispose();
        memory?.Dispose(); memory = null;
        process?.Dispose(); process = null;
        Volatile.Write(ref processId, 0);
        var snapshot = OverlaySnapshot.Empty(status);
        Volatile.Write(ref stopped, snapshot);
        return snapshot;
    }
    public void Dispose() { lock (gate) Disconnect("Lecture arrêtée."); }
}
