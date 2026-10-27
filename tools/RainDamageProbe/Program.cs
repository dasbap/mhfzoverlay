using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using MHFZ_Overlay.Services;
using MHFZ_Overlay.Services.Memory;

Console.OutputEncoding = new UTF8Encoding(false);
if (args.Length == 2 && args[0] == "--replay")
{
    CaptureReplay.Run(args[1]);
    return;
}
Console.WriteLine("Rain DPS - diagnostic en lecture seule");
Console.WriteLine("Aucune injection, aucune ecriture dans le jeu.");
Console.WriteLine("Le releve JSON est cree a cote de ce programme. Ctrl+C pour terminer.");
bool running = true;
Console.CancelKeyPress += (_, e) => { e.Cancel = true; running = false; };
try
{
    int limit = int.MaxValue;
    string? relayAddress = null;
    bool relayTest = false;
    bool combatCapture = false;
    bool iceAgeCheck = false;
    bool rosterCheck = false;
    for (int argument = 0; argument < args.Length; argument++)
    {
        if (args[argument] == "--samples" && argument + 1 < args.Length) limit = int.Parse(args[++argument]);
        else if (args[argument] == "--relay" && argument + 1 < args.Length) relayAddress = args[++argument];
        else if (args[argument] == "--relay-test") relayTest = true;
        else if (args[argument] == "--combat-capture") combatCapture = true;
        else if (args[argument] == "--ice-age-check") iceAgeCheck = true;
        else if (args[argument] == "--roster-check") rosterCheck = true;
        else throw new ArgumentException("Argument non reconnu.");
    }
    if (combatCapture && relayAddress != null)
        throw new ArgumentException("Le releve de combat est local uniquement ; retirer --relay.");
    using var relay = relayAddress == null ? null : new ProbeRelay(relayAddress);
    Console.WriteLine(relay == null ? "Aucun envoi reseau." : "Relais prive active : les observations sont partagees avec l'hote.");
    if (relayTest)
    {
        if (relay == null) throw new ArgumentException("Le test exige --relay.");
        relay.Publish(JsonSerializer.Serialize(new { Type = "relay-test", Utc = DateTime.UtcNow }));
        relay.Dispose();
        Console.WriteLine("Records envoyes : " + relay.SentRecords);
        Environment.ExitCode = relay.SentRecords > 0 ? 0 : 1;
        return;
    }
    using var process = GameProcess.Find() ?? throw new InvalidOperationException("Lance Rain Frontier avant cette sonde.");
    var profile = GameProcess.DetectMemoryProfile(process);
    if (!profile.IsRainFrontier || !profile.LegacyOffsetsValidated || !profile.IsHighGradeEdition)
        throw new InvalidOperationException("Profil Rain HGE non reconnu : aucune lecture de combat effectuee.");
    using var memory = new ReadOnlyProcessMemory(process.Id);
    long engine = profile.EngineBaseAddress;
    if (rosterCheck)
    {
        var context = memory.Read(engine + 0xE7FFF3C, 4);
        var local = context == null ? null : memory.Read(BitConverter.ToUInt32(context, 0) + 0x23F8L, 1);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Type = "roster-check", Utc = DateTime.UtcNow,
            LocalActor = local is { Length: 1 } && local[0] < 4 ? (int?)local[0] : null,
            Members = Enumerable.Range(0, 4).Select(actor => RainPartyReader.Read(memory.Read, engine, actor)).ToArray(),
        }));
        return;
    }
    if (iceAgeCheck)
    {
        var deferred = new ObservedIceAgeDamage();
        int pendingReadings = 0, confirmed = 0, lastRaw = 0;
        for (int tick = 0; running && tick < Math.Min(limit, 500); tick++)
        {
            var questBytes = memory.Read(engine + 0xEBEE53C, 2);
            int quest = questBytes == null ? 0 : BitConverter.ToUInt16(questBytes, 0);
            long root = quest is 23527 or 23628 ? 0xE37DF18 : 0xE37DD38;
            var sample = quest == 0 ? null : RainHealthDamageReader.Read(memory.Read, engine, root, 0);
            if (sample != null)
            {
                var effect = RainIceAgeDamageReader.Read(memory.Read, engine, sample.Entity);
                if (HgeMonsterHealthReader.Read(memory.Read, engine, root, 0) != sample.Health) effect = null;
                var evidence = deferred.Observe(sample.Entity, sample.Health, effect, Environment.TickCount64);
                if (effect?.RawDamage > 0) pendingReadings++;
                if (evidence.NativeActor.HasValue) confirmed++;
                if (evidence.Consumed || (effect?.RawDamage > 0 && lastRaw == 0))
                    Console.WriteLine(JsonSerializer.Serialize(new { Utc = DateTime.UtcNow,
                        sample.Health, Effect = effect, Evidence = evidence }));
                lastRaw = effect?.RawDamage ?? 0;
            }
            Thread.Sleep(10);
        }
        Console.WriteLine(JsonSerializer.Serialize(new { PendingReadings = pendingReadings, ConfirmedConsumptions = confirmed }));
        return;
    }
    string logPath = Path.Combine(AppContext.BaseDirectory, $"RainDamage-{DateTime.UtcNow:yyyyMMdd-HHmmss}.jsonl");
    using var log = new StreamWriter(new FileStream(logPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
    Console.WriteLine("Releve : " + logPath);
    if (combatCapture)
    {
        CombatCapture.Run(memory, engine, log, limit, () => running);
        Console.WriteLine("Releve termine : " + logPath);
        return;
    }
    var names = new string?[4];
    int localActor = -1, lastQuest = -1, lastFloor = -1, lastMonster = -1;
    int? lastHp = null;
    long lastRoster = 0, lastFlush = 0;
    for (int tick = 0; running && tick < limit; tick++)
    {
        long now = Environment.TickCount64;
        int quest = U16(engine + 0xEBEE53C) ?? 0;
        bool road = quest is 23527 or 23628;
        int floor = road ? U16(engine + 0xE87FAF0) ?? -1 : -1;
        long root = road ? 0xE37DF18 : 0xE37DD38;
        if (now - lastRoster >= 500)
        {
            lastRoster = now;
            var context = memory.Read(engine + 0xE7FFF3C, 4);
            var local = context == null ? null : memory.Read(BitConverter.ToUInt32(context, 0) + 0x23F8L, 1);
            localActor = local is { Length: 1 } && local[0] < 4 ? local[0] : -1;
            var members = new List<RainPartyReader.Member>();
            for (int actor = 0; actor < 4; actor++)
            {
                var member = RainPartyReader.Read(memory.Read, engine, actor);
                names[actor] = member?.Name;
                if (member != null) members.Add(member);
            }
            Emit(new { Type = "roster", Utc = DateTime.UtcNow, Quest = quest, Floor = floor, LocalActor = localActor, Members = members });
        }
        int monster = quest == 0 ? 0 : RainLoadedMonsterReader.ReadId(memory.Read, engine, root, 0);
        if (quest != lastQuest || floor != lastFloor || monster != lastMonster)
        {
            lastHp = null;
            lastQuest = quest; lastFloor = floor; lastMonster = monster;
            Console.WriteLine($"Quete {quest}, etage {floor}, monstre {monster}, toi : {(localActor >= 0 ? names[localActor] : "inconnu")}");
        }
        var sample = monster == 0 ? null : RainHealthDamageReader.Read(memory.Read, engine, root, 0);
        if (sample != null && sample.Health != lastHp)
        {
            string? source = sample.Actor.HasValue ? names[sample.Actor.Value] : null;
            int? loss = lastHp.HasValue ? lastHp.Value - sample.Health : null;
            Emit(new { Type = "health", Utc = DateTime.UtcNow, Quest = quest, Floor = floor, Monster = monster,
                Before = lastHp, Health = sample.Health, Loss = loss, NativeActor = sample.Actor, Source = source, LocalActor = localActor, sample.Counters,
                Halk = memory.Read(engine + 0xE7FE233, 1)?[0] });
            if (loss > 0)
                Console.WriteLine($"PV {lastHp} -> {sample.Health} : -{loss} THP ; source lue : {source ?? "INCONNUE"} (acteur {sample.Actor?.ToString() ?? "?"})");
            else Console.WriteLine($"PV observes : {sample.Health}");
            lastHp = sample.Health;
        }
        if (now - lastFlush >= 1000) { log.Flush(); lastFlush = now; }
        Thread.Sleep(10);
    }
    Console.WriteLine("Releve termine : " + logPath);
    void Emit(object value)
    {
        string json = JsonSerializer.Serialize(value);
        log.WriteLine(json);
        relay?.Publish(json);
    }
    ushort? U16(long address)
    {
        var bytes = memory.Read(address, 2);
        return bytes == null ? null : BitConverter.ToUInt16(bytes, 0);
    }
}
catch (Exception error)
{
    Console.WriteLine("Arret du diagnostic : " + error.Message);
    Console.WriteLine("Si Windows refuse la lecture du jeu, relance cette sonde en administrateur.");
    if (!Console.IsInputRedirected) { Console.WriteLine("Appuie sur Entree pour fermer."); Console.ReadLine(); }
    Environment.ExitCode = 1;
}
