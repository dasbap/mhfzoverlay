using System.Diagnostics;
using System.Text.Json;
using MHFZ_Overlay.Services.Memory;
using RainOverlay.Core;


// Explicit, bounded diagnostic. Never started by the overlay.
if (args.Length != 1 || (args[0] != "--capture-30s" && args[0] != "--parts-30s" && args[0] != "--equipment-once" && args[0] != "--critical-once" && args[0] != "--party-equipment-once" && args[0] != "--lobby-once"))
{
    Console.WriteLine("Explicit live capture: --capture-30s, --parts-30s, --equipment-once, --party-equipment-once, --lobby-once or --critical-once (read only)");
    return;
}
var clients = new[] { "client", "mhf" }.SelectMany(Process.GetProcessesByName).ToArray();
try
{
    if (clients.Length != 1) throw new InvalidOperationException("Expected exactly one game client.");
    using var memory = new ReadOnlyProcessMemory(clients[0].Id);
    var engine = MemoryModuleResolver.FindRainHgeEngine(memory)
        ?? throw new InvalidOperationException("Engine signatures not recognized. No gameplay reads.");
    if (args[0] == "--critical-once")
    {
        var equipment = RainEquipmentReader.Read(memory.Read, engine);
        if (equipment == null) throw new InvalidOperationException("Local equipment unavailable. Research refused.");
        byte[]? Read(long offset, int count) => MemoryReadGuard.Read(memory.Read, engine + offset, count);
        var area = Read(0xDC6BF48, 2); var quest = Read(0xEBEE53C, 2);
        var bytes = Read(0xDC6BEF0, 0x80); // actor zero + 0x7A0, bounded native-stat neighborhood
        var after = Read(0xDC6BEF0, 0x80);
        if (bytes == null || after == null || !bytes.SequenceEqual(after)
            || area == null || quest == null || Read(0xDC6BF48, 2) is not byte[] areaAfter || !area.SequenceEqual(areaAfter)
            || Read(0xEBEE53C, 2) is not byte[] questAfter || !quest.SequenceEqual(questAfter)
            || RainLocalActorReader.Read(memory.Read, engine) != 0 || !MemoryModuleResolver.IsKnownHgeEngine(memory.Read, engine))
            throw new InvalidOperationException("Stat block or context unstable. Research discarded.");
        var gearAfter = RainEquipmentReader.Read(memory.Read, engine);
        if (gearAfter == null || equipment.WeaponType != gearAfter.WeaponType
            || JsonSerializer.Serialize(equipment.Pieces) != JsonSerializer.Serialize(gearAfter.Pieces))
            throw new InvalidOperationException("Equipment changed. Research discarded.");
        Console.WriteLine(JsonSerializer.Serialize(new { Status = "Research only; no affinity reader validated", equipment.Statistics,
            Words = Enumerable.Range(0, bytes.Length / 2).Select(i => new { ActorOffset = $"0x{0x7A0 + i * 2:X}", Value = BitConverter.ToUInt16(bytes, i * 2) }) }, new JsonSerializerOptions { WriteIndented = true }));
        return;
    }
    if (args[0] == "--equipment-once")
    {
        var equipment = RainEquipmentReader.Read(memory.Read, engine);
        Console.WriteLine(JsonSerializer.Serialize(new { Status = equipment == null ? "Equipment unavailable" : "Recognized equipment", Equipment = equipment }, new JsonSerializerOptions { WriteIndented = true }));
        return;
    }
    if (args[0] == "--lobby-once")
    {
        var lobby = RainLobbyReader.Read(memory, memory.Read, engine);
        if (lobby == null)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { Status = "Lobby table not validated" }));
            return;
        }
        int? gearOffset = RainLobbyReader.FindCommonFieldOffset(memory.Read, engine, lobby.TableAddress, 0x3A0, 0x70);
        int? headerOffset = RainLobbyReader.FindCommonFieldOffset(memory.Read, engine, lobby.TableAddress, 0, 0x12);
        int? activeSkillsOffset = RainLobbyReader.FindCommonFieldOffset(memory.Read, engine, lobby.TableAddress, 0xBCC, 38);
        int? automaticSkillsOffset = RainLobbyReader.FindCommonFieldOffset(memory.Read, engine, lobby.TableAddress, 0xBF6, 14);
        int? resistancesOffset = RainLobbyReader.FindCommonFieldOffset(memory.Read, engine, lobby.TableAddress, 0xC10, 20);
        int? defenseOffset = RainLobbyReader.FindCommonFieldOffset(memory.Read, engine, lobby.TableAddress, 0x7A8, 2);
        var members = lobby.Members.Select(member => new
        {
            member.Index,
            member.Name,
            Equipment = member.Entry == null ? null : RainEquipmentReader.ReadLobbyEntry(member.Entry) is EquipmentReading gear ? EquipmentSkillCatalog.Enrich(gear) : null,
            EntryHex = member.Index < 4 || member.Name.Equals("sleepy", StringComparison.OrdinalIgnoreCase) || member.Name == "200IQ" || member.Name.Equals("Papi", StringComparison.OrdinalIgnoreCase)
                ? Convert.ToHexString(memory.Read(lobby.TableAddress + member.Index * (long)RainLobbyReader.EntryStride, RainLobbyReader.EntryStride) ?? Array.Empty<byte>())
                : null
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Status = "Lobby table validated",
            lobby.TableAddress,
            Count = lobby.Members.Length,
            GearOffset = gearOffset,
            HeaderOffset = headerOffset,
            ActiveSkillsOffset = activeSkillsOffset,
            AutomaticSkillsOffset = automaticSkillsOffset,
            ResistancesOffset = resistancesOffset,
            DefenseOffset = defenseOffset,
            Members = members,
            LocalEquipment = RainEquipmentReader.Read(memory.Read, engine),
            PartyEquipment = RainEquipmentReader.ReadParty(memory.Read, engine),
            NativeActors = Enumerable.Range(0, 4).Select(actor => new
            {
                Actor = actor,
                Header = Convert.ToHexString(memory.Read(engine + 0xDC6B750 + actor * 0x1050L, 0x12) ?? Array.Empty<byte>()),
                Gear = Convert.ToHexString(memory.Read(engine + 0xDC6B750 + actor * 0x1050L + 0x3A0, 0x70) ?? Array.Empty<byte>())
            })
        }, new JsonSerializerOptions { WriteIndented = true }));
        return;
    }
    if (args[0] == "--party-equipment-once")
    {
        var members = RainEquipmentReader.ReadParty(memory.Read, engine);
        var result = members.Select(member => new
        {
            member.NativeActor,
            member.Name,
            member.IsLocal,
            Pieces = member.Equipment.Pieces.Select(piece => new { piece.Slot, piece.Id, piece.Name, piece.Level })
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { Status = result.Length == 0 ? "No native player equipment" : "Recognized party equipment", Members = result }, new JsonSerializerOptions { WriteIndented = true }));
        return;
    }    var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RainOverlay", "diagnostics");
    Directory.CreateDirectory(folder);
    bool partsMode = args[0] == "--parts-30s";
    var path = Path.Combine(folder, $"{(partsMode ? "parts" : "combat")}-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.jsonl");
    using var writer = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
    var telemetry = new Telemetry(memory.Read, engine);
    var timer = Stopwatch.StartNew();
    using var cadence = new PeriodicTimer(TimeSpan.FromMilliseconds(partsMode ? 50 : SnapshotPump.IntervalMilliseconds));
    Console.WriteLine(path);
    while (timer.ElapsedMilliseconds < 30000 && !clients[0].HasExited)
    {
        if (partsMode)
        {
            if (!MemoryModuleResolver.IsKnownHgeEngine(memory.Read, engine))
            {
                writer.WriteLine(JsonSerializer.Serialize(new { At = timer.ElapsedMilliseconds, Status = "Signature invalidated; stopped" }));
                break;
            }
            var candidates = Enumerable.Range(0, 4).Select(slot => MonsterPartHealthReader.Read(memory.Read, engine, slot)).ToArray();
            writer.WriteLine(JsonSerializer.Serialize(new { At = timer.ElapsedMilliseconds,
                Status = "Research candidates; not validated part health", Candidates = candidates }));
            writer.Flush();
            if (!await cadence.WaitForNextTickAsync()) break;
            continue;
        }
        var snapshot = telemetry.Poll(Environment.TickCount64);
        var evidence = new List<object>();
        if (snapshot.Monsters.Length > 0 && MemoryModuleResolver.IsKnownHgeEngine(memory.Read, engine))
        {
            var road = memory.Read(engine + 0xDCD4490, 1);
            if (road != null)
                foreach (var monster in snapshot.Monsters)
                {
                    var raw = RainHealthDamageReader.Read(memory.Read, engine,
                        road[0] > 0 ? 0xE37DF18 : 0xE37DD38, monster.Slot);
                    // A later read is diagnostic evidence, not the source of the preceding snapshot.
                    if (raw != null && raw.Entity == monster.Entity)
                        evidence.Add(new { monster.Slot, Sample = raw });
                }
        }
        writer.WriteLine(JsonSerializer.Serialize(new { At = timer.ElapsedMilliseconds, Snapshot = snapshot, Evidence = evidence }));
        writer.Flush();
        if (snapshot.Status.StartsWith("Moteur inconnu", StringComparison.Ordinal)) break;
        if (!await cadence.WaitForNextTickAsync()) break;
    }
    Console.WriteLine("Capture finished.");
}
catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(ex.Message + " No elevated retry.");
    Environment.ExitCode = 1;
}
finally
{
    foreach (var client in clients) client.Dispose();
}
