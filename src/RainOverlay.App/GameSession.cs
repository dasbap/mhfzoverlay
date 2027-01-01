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
    private int lobbyRequested;
    public bool EquipmentRequested { set => Volatile.Write(ref equipmentRequested, value ? 1 : 0); }
    public bool LobbyRequested { set => Volatile.Write(ref lobbyRequested, value ? 1 : 0); }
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
            var engine = MemoryModuleResolver.FindEngineCandidate(reader);
            return engine.HasValue
                ? engine.Value.Verified
                    ? $"Jeu detecte (PID {candidate.Id}) : moteur compatible."
                    : $"VERSION NON VERIFIEE (PID {candidate.Id}) : tentative de lecture experimentale; donnees potentiellement incorrectes."
                : "Jeu detecte, moteur non reconnu. " + MemoryModuleResolver.Diagnose(reader);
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
                var engineCandidate = MemoryModuleResolver.FindEngineCandidate(memory);
                if (!engineCandidate.HasValue) return Disconnect("Jeu détecté, image du moteur introuvable. " + MemoryModuleResolver.Diagnose(memory));
                long engine = engineCandidate.Value.Address;
                bool engineVerified = engineCandidate.Value.Verified;
                var owner = memory;
                var client = process;
                var telemetry = new Telemetry(owner.Read, engine, engineVerified ? MemoryModuleResolver.IsKnownHgeEngine : MemoryModuleResolver.IsPlausibleUpdatedHgeEngine);
                var equipment = new PartyEquipmentMonitor(() => RainEquipmentReader.ReadParty(owner.Read, engine));
                long? lobbyTable = null;
                long lastLobbyScan = long.MinValue;
                long lastLobbyRead = long.MinValue;
                RainLobbyReading? cachedLobby = null;
                Volatile.Write(ref processId, client.Id);
                pump = new SnapshotPump(() =>
                {
                    lock (gate)
                    {
                        if (!ReferenceEquals(memory, owner)) return OverlaySnapshot.Empty("Session fermée.");
                        if (client.HasExited) return Disconnect("Jeu fermé. Lecture arrêtée.");
                        var now = Environment.TickCount64;
                        var snapshot = telemetry.Poll(now);
                        if (!engineVerified) snapshot = snapshot with { Status = "VERSION NON VERIFIEE - lecture experimentale; donnees potentiellement incorrectes. " + snapshot.Status };
                        if (snapshot.Status.StartsWith("Moteur inconnu", StringComparison.Ordinal))
                            return Disconnect(snapshot.Status);
                        var partyEquipment = equipment.Poll(now, Volatile.Read(ref equipmentRequested) != 0);
                        var questBytes = owner.Read(engine + 0xEBEE53C, 2);
                        if (questBytes != null && BitConverter.ToUInt16(questBytes) == 0)
                        {
                            RainLobbyReading? lobby = null;
                            if (Volatile.Read(ref lobbyRequested) != 0 && (lastLobbyRead == long.MinValue || now - lastLobbyRead >= 1500)) { lastLobbyRead = now; if (lobbyTable.HasValue) cachedLobby = RainLobbyReader.ReadAt(owner.Read, engine, lobbyTable.Value); }
                            lobby = cachedLobby;
                            if (Volatile.Read(ref lobbyRequested) != 0 && lobby == null && (lastLobbyScan == long.MinValue || now - lastLobbyScan >= 60000))
                            {
                                lastLobbyScan = now;
                                lobby = RainLobbyReader.Read(owner, owner.Read, engine);
                                lobbyTable = lobby?.TableAddress;
                            }
                            var lobbyMembers = lobby?.Members.Select(m =>
                            {
                                var decoded = m.Entry == null ? null : RainEquipmentReader.ReadLobbyEntry(m.Entry);
                                if (decoded != null)
                                {
                                    var computed = EquipmentSkillCatalog.Enrich(decoded);
                                    var native = partyEquipment.FirstOrDefault(p => string.Equals(p.Name, m.Name, StringComparison.OrdinalIgnoreCase) && EquipmentSkillCatalog.Matches(decoded, p.Equipment) && p.Equipment.ActiveSkills is { Length: > 0 });
                                    decoded = native == null ? computed : native.Equipment with
                                    {
                                        ActiveSkills = native.Equipment.ActiveSkills is { Length: > 0 } ? native.Equipment.ActiveSkills : computed.ActiveSkills,
                                        AutomaticSkills = native.Equipment.AutomaticSkills is { Length: > 0 } ? native.Equipment.AutomaticSkills : computed.AutomaticSkills,
                                        ZenithSkills = computed.ZenithSkills
                                    };
                                }
                                return new LobbyMemberReading(m.Index, m.Name, decoded);
                            }).ToArray() ?? Array.Empty<LobbyMemberReading>();
                            snapshot = snapshot with { Context = GameContext.Town, LobbyMembers = lobbyMembers, Party = Array.Empty<PartyReading>(), Monsters = Array.Empty<MonsterReading>() };
                        }
                        return snapshot with
                        {
                            Equipment = partyEquipment.FirstOrDefault(member => member.IsLocal)?.Equipment,
                            PartyEquipment = partyEquipment
                        };
                    }
                }, ex =>
                {
                    lock (gate)
                        if (ReferenceEquals(memory, owner)) Disconnect("Lecture interrompue : " + ex.Message);
                });
                return OverlaySnapshot.Empty(engineVerified ? "Moteur verifie - lecture seule." : "VERSION NON VERIFIEE - tentative avec les anciens offsets; donnees potentiellement incorrectes.");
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
