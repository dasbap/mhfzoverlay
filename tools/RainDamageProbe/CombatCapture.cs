using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using MHFZ_Overlay.Services.Memory;

// Diagnostic only. Raw network senders and animation states are not hit owners.
internal static class CombatCapture
{
    public static void Run(ReadOnlyProcessMemory memory, long engine, StreamWriter log,
        int limit, Func<bool> running)
    {
        var previous = new Dictionary<string, byte[]>();
        Write(new { Type = "capture-start", Schema = 1, Utc = DateTime.UtcNow,
            Engine = engine, IntervalMs = 10, StopwatchFrequency = Stopwatch.Frequency,
            Attribution = "Unknown unless independently validated; snapshots are not atomic" });
        for (int tick = 0; tick < limit && running(); tick++)
        {
            long started = Stopwatch.GetTimestamp();
            DateTime utc = DateTime.UtcNow;
            int? quest = U16(engine + 0xEBEE53C);
            bool road = quest is 23527 or 23628;
            long root = road ? 0xE37DF18 : 0xE37DD38;
            var contextBytes = memory.Read(engine + 0xE7FFF3C, 4);
            long? context = contextBytes == null ? null : BitConverter.ToUInt32(contextBytes, 0);
            var status = context >= 0x10000 ? memory.Read(context.Value + 0x2300, 0x700) : null;
            int? local = status != null && status[0xF8] < 4 ? status[0xF8] : null;
            var monsters = new List<object>();
            if (quest > 0)
                for (int slot = 0; slot < 4; slot++)
                {
                    int id = RainLoadedMonsterReader.ReadId(memory.Read, engine, root, slot);
                    if (id == 0) continue;
                    var sample = RainHealthDamageReader.Read(memory.Read, engine, root, slot);
                    var extraPointerBytes = sample == null ? null : memory.Read(sample.Entity + 0xD80, 4);
                    uint extraPointer = extraPointerBytes == null ? 0 : BitConverter.ToUInt32(extraPointerBytes, 0);
                    long extraAddress = extraPointer >= 0x10000 ? extraPointer : engine + 0xE800188;
                    var extraDamage = sample == null ? null : memory.Read(extraAddress + 0x4E, 16);
                    var extraPointerAfter = sample == null ? null : memory.Read(sample.Entity + 0xD80, 4);
                    var extraDamageAfter = sample == null ? null : memory.Read(extraAddress + 0x4E, 16);
                    bool extraCoherent = extraPointerBytes != null && extraPointerAfter != null
                        && extraPointerBytes.AsSpan().SequenceEqual(extraPointerAfter)
                        && extraDamage != null && extraDamageAfter != null
                        && extraDamage.AsSpan().SequenceEqual(extraDamageAfter);
                    Delta($"part-extra-damage-{slot}", extraCoherent ? extraDamage : null);
                    var iceAge = sample == null ? null : RainIceAgeDamageReader.Read(memory.Read, engine, sample.Entity);
                    var tonfa = sample == null ? null : RainTonfaBlastReader.Read(memory.Read, engine, sample.Entity);
                    bool iceAgeCoherent = sample != null
                        && HgeMonsterHealthReader.Read(memory.Read, engine, root, slot) == sample.Health;
                    Delta($"monster-{slot}", sample == null ? null : memory.Read(sample.Entity, 0xEF0));
                    var descriptorBytes = sample == null ? null : memory.Read(sample.Entity + 0x8C8, 4);
                    uint descriptor = descriptorBytes == null ? 0 : BitConverter.ToUInt32(descriptorBytes, 0);
                    Delta($"descriptor-{slot}", descriptor >= 0x10000 ? memory.Read(descriptor, 0x180) : null);
                    var descriptorAfter = sample == null ? null : memory.Read(sample.Entity + 0x8C8, 4);
                    monsters.Add(new { Slot = slot, Monster = id, Sample = sample,
                        ExtraDamageAddress = extraAddress, ExtraDamageCoherent = extraCoherent,
                        IceAge = iceAgeCoherent ? iceAge : null, IceAgeCoherent = iceAgeCoherent,
                        Tonfa = iceAgeCoherent ? tonfa : null,
                        DescriptorPointer = descriptor,
                        DescriptorPointerAfter = descriptorAfter == null ? (uint?)null : BitConverter.ToUInt32(descriptorAfter, 0) });
                }
            Delta("context", status);
            Delta("players", memory.Read(engine + 0xDC6B750, 8 * 0x1050));
            // 10A7E850 resolves these native actor extensions (stride 0x9D0).
            Delta("player-extensions", memory.Read(engine + 0xE2A32F0, 8 * 0x9D0));
            Delta("party-flags", memory.Read(engine + 0xE6CCC20, 16));
            Delta("attack-workspace", memory.Read(engine + 0xEC9E000, 0x4000));
            Delta("hit-workspace", memory.Read(engine + 0xECB2000, 0x3000));
            Delta("personal-counter", memory.Read(engine + 0xE8DCF00, 0x80));
            // Ravi-specific diagnostics only: none of these fields is yet an
            // attributed hit. Keep their transitions with the existing evidence.
            Delta("quest-runtime", memory.Read(engine + 0xED52800, 0x200));
            Delta("raviente-events", memory.Read(engine + 0xED3AD00, 0x1000));
            Delta("raviente-area", memory.Read(engine + 0xED5F000, 0x500));
            Delta("session-entity", ReadPointer(0xE8001EC, 0xC00));
            Delta("network-authority", ReadPointer(0xE80DB44, 0x200));
            Delta("network", memory.Read(engine + 0xE3CBEA8, 0xB600));
            Write(new { Type = "frame", Tick = tick, Utc = utc, Started = started,
                Finished = Stopwatch.GetTimestamp(), Quest = quest,
                QuestAfter = U16(engine + 0xEBEE53C), Floor = road ? U16(engine + 0xE87FAF0) : null,
                Halk = memory.Read(engine + 0xE7FE233, 1)?[0],
                QuestState = memory.Read(engine + 0xED52892, 1)?[0],
                InitialTime = ReadInt(0x2AFA820), RemainingTime = ReadInt(0xE7FE170),
                LocalActor = local, Context = context, Monsters = monsters });
            if (tick % 100 == 0) log.Flush();
            Thread.Sleep(10);

            void Delta(string region, byte[]? bytes)
            {
                if (bytes == null)
                {
                    previous.Remove(region);
                    Write(new { Type = "unreadable", Tick = tick, Utc = utc, Region = region });
                    return;
                }
                previous.TryGetValue(region, out var old);
                var changes = new Dictionary<string, string>();
                for (int offset = 0; offset < bytes.Length; offset += 32)
                {
                    int length = Math.Min(32, bytes.Length - offset);
                    if (old == null || !bytes.AsSpan(offset, length).SequenceEqual(old.AsSpan(offset, length)))
                        changes[offset.ToString("X")] = Convert.ToHexString(bytes, offset, length);
                }
                if (changes.Count > 0)
                    Write(new { Type = "delta", Tick = tick, Utc = utc, Region = region,
                        Full = old == null, Length = bytes.Length, Changes = changes });
                previous[region] = bytes;
            }
        }
        Write(new { Type = "capture-end", Utc = DateTime.UtcNow });
        log.Flush();

        void Write(object value) => log.WriteLine(JsonSerializer.Serialize(value));
        ushort? U16(long address)
        {
            var bytes = memory.Read(address, 2);
            return bytes == null ? null : BitConverter.ToUInt16(bytes, 0);
        }
        int? ReadInt(long offset)
        {
            var bytes = memory.Read(engine + offset, 4);
            return bytes == null ? null : BitConverter.ToInt32(bytes, 0);
        }
        byte[]? ReadPointer(long offset, int length)
        {
            var bytes = memory.Read(engine + offset, 4);
            uint pointer = bytes == null ? 0 : BitConverter.ToUInt32(bytes, 0);
            return pointer >= 0x10000 ? memory.Read(pointer, length) : null;
        }
    }
}
