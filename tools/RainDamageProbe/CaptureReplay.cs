using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using MHFZ_Overlay.Services.Memory;

internal static class CaptureReplay
{
    // Run the real attribution trackers on recorded frames, with no game access.
    public static void Run(string path)
    {
        var previous = new ObservedHealthDamageTracker();
        var conservative = new ObservedHealthDamageTracker();
        var iceAgeTracker = new ObservedHealthDamageTracker();
        var iceAge = new Dictionary<int, ObservedIceAgeDamage>();
        var tonfa = new Dictionary<int, ObservedTonfaBlast>();
        int quest = 0, floor = -1, frames = 0;
        using var source = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        while (source.ReadLine() is string line)
        {
            JsonDocument doc;
            try { doc = JsonDocument.Parse(line); }
            catch (JsonException) { continue; }
            using (doc)
            {
                var row = doc.RootElement;
                if (!row.TryGetProperty("Type", out var type) || type.GetString() != "frame") continue;
                frames++;
                if (row.GetProperty("Quest").ValueKind != JsonValueKind.Number) continue;
                int currentQuest = row.GetProperty("Quest").GetInt32();
                var questAfter = row.GetProperty("QuestAfter");
                if (currentQuest == 0 || questAfter.ValueKind != JsonValueKind.Number
                    || questAfter.GetInt32() != currentQuest) continue;
                int currentFloor = row.GetProperty("Floor").ValueKind == JsonValueKind.Number
                    ? row.GetProperty("Floor").GetInt32() : -1;
                if (quest != currentQuest || floor != currentFloor)
                {
                    // Keep the capture's cumulative totals across encounters.
                    previous.NewEncounter();
                    conservative.NewEncounter();
                    iceAgeTracker.NewEncounter();
                    iceAge.Clear();
                    tonfa.Clear();
                    quest = currentQuest; floor = currentFloor;
                }
                var localField = row.GetProperty("LocalActor");
                if (localField.ValueKind != JsonValueKind.Number) continue;
                int local = localField.GetInt32();
                if (local < 0 || local > 3) continue;
                long time = DateTimeOffset.Parse(row.GetProperty("Utc").GetString()!,
                    System.Globalization.CultureInfo.InvariantCulture).ToUnixTimeMilliseconds();
                foreach (var monster in row.GetProperty("Monsters").EnumerateArray())
                {
                    int slot = monster.GetProperty("Slot").GetInt32();
                    // The live Road sampler tracks slot zero; other slots can
                    // contain small monsters and must not inflate its replay.
                    if (currentQuest is 23527 or 23628 && slot != 0) continue;
                    if (monster.TryGetProperty("IceAgeCoherent", out var coherent)
                        && coherent.ValueKind == JsonValueKind.False) continue;
                    var sample = monster.GetProperty("Sample");
                    if (sample.ValueKind == JsonValueKind.Null) continue;
                    int? actor = sample.GetProperty("Actor").ValueKind == JsonValueKind.Number
                        ? RainPartyReader.LogicalActor(sample.GetProperty("Actor").GetInt32(), local) : null;
                    var counters = RainPartyReader.LogicalCounters(sample.GetProperty("Counters").EnumerateArray()
                        .Select(x => x.GetUInt16()).ToArray(), local);
                    long entity = sample.GetProperty("Entity").GetInt64();
                    int id = monster.GetProperty("Monster").GetInt32();
                    int hp = sample.GetProperty("Health").GetInt32();
                    previous.Observe(entity, id, hp, actor, counters, time);
                    conservative.Observe(entity, id, hp, actor, counters, time, true);
                    if (!iceAge.TryGetValue(slot, out var effectTracker))
                    {
                        effectTracker = new ObservedIceAgeDamage();
                        iceAge.Add(slot, effectTracker);
                    }
                    RainIceAgeDamageReader.Sample? pendingEffect = null;
                    if (monster.TryGetProperty("IceAge", out var effect) && effect.ValueKind == JsonValueKind.Object)
                        pendingEffect = new(effect.GetProperty("RawDamage").GetInt32(), effect.GetProperty("Defense").GetSingle(),
                            effect.GetProperty("NativeActor").ValueKind == JsonValueKind.Number
                                ? effect.GetProperty("NativeActor").GetInt32() : null);
                    var evidence = effectTracker.Observe(entity, hp, pendingEffect, time);
                    if (!tonfa.TryGetValue(slot, out var blastTracker))
                    {
                        blastTracker = new ObservedTonfaBlast();
                        tonfa.Add(slot, blastTracker);
                    }
                    RainTonfaBlastReader.Sample? blastSample = null;
                    if (monster.TryGetProperty("Tonfa", out var blastData) && blastData.ValueKind == JsonValueKind.Object)
                        blastSample = blastData.Deserialize<RainTonfaBlastReader.Sample>();
                    var blast = blastTracker.Observe(entity, hp, blastSample, time);
                    int? effectActor = evidence.NativeActor.HasValue
                        ? RainPartyReader.LogicalActor(evidence.NativeActor.Value, local) : null;
                    iceAgeTracker.Observe(entity, id, hp, evidence.Consumed ? effectActor : actor, counters, time,
                        requireContributionEvidence: currentQuest != 23628,
                        confirmedDeferredSource: effectActor.HasValue,
                        confirmedTeamEffect: evidence.IsPeriodicDamage || blast.Confirmed,
                        confirmedTeamEffectAt: blast.Confirmed ? blast.DamageMilliseconds : evidence.DamageMilliseconds);
                }
            }
        }
        Console.WriteLine(JsonSerializer.Serialize(new { Frames = frames,
            Previous = new { previous.Damage, previous.UnassignedDamage,
                previous.TeamEffectDamage, Total = previous.OverallDamage },
            Conservative = new { conservative.Damage, conservative.UnassignedDamage,
                conservative.TeamEffectDamage, Total = conservative.OverallDamage },
            WithIceAge = new { iceAgeTracker.Damage, iceAgeTracker.UnassignedDamage,
                iceAgeTracker.TeamEffectDamage, Total = iceAgeTracker.OverallDamage },
            Scope = "Road slot zero only; all sampled slots for other quests",
            Note = "Conservative forces human-party checks; WithIceAge exempts solo Road and uses recorded IceAge evidence when available. Not proof of per-hit attribution." }));
    }
}
