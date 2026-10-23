using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using MHFZ_Overlay.Services;
using MHFZ_Overlay.Services.Memory;

using var process = GameProcess.Find() ?? throw new InvalidOperationException("Launch the game first.");
var profile = GameProcess.DetectMemoryProfile(process);
if (!profile.IsRainFrontier || !profile.LegacyOffsetsValidated)
    throw new InvalidOperationException("No recognized Rain HGE engine.");
using var memory = new ReadOnlyProcessMemory(process.Id);
long engineBase = profile.EngineBaseAddress;
ushort? U16(long address) { var b = memory.Read(address, 2); return b == null ? null : BitConverter.ToUInt16(b, 0); }
uint? U32(long address) { var b = memory.Read(address, 4); return b == null ? null : BitConverter.ToUInt32(b, 0); }
int? Hp(int slot)
{
    var monsterId = memory.Read(engineBase + 0x1BEF3D9 + slot, 1);
    if (U16(engineBase + 0xEBEE53C) == 0 || monsterId == null || monsterId[0] == 0) return null;
    return HgeMonsterHealthReader.Read(memory.Read, engineBase, 0xE37DD38, slot);
}

int samples = args.Length > 0 ? int.Parse(args[0]) : 1;
int interval = args.Length > 1 ? int.Parse(args[1]) : 1000;
var stable = new StableHealthSample[] { new (), new (), new (), new () };
for (int sample = 0; sample < samples; sample++)
{
    var rawHealth = Enumerable.Range(0, 4).Select(Hp).ToArray();
    Console.WriteLine(JsonSerializer.Serialize(new {
        Utc = DateTime.UtcNow, Engine = engineBase.ToString("X8"),
        Area = U16(engineBase + 0xDC6BF48), Quest = U16(engineBase + 0xEBEE53C),
        Damage = U16(engineBase + 0xE8DCF18), Hits = U16(engineBase + 0xECB2DC6),
        Timer = U32(engineBase + 0xE7FE170), TimeLimit = U32(engineBase + 0x2AFA820),
        Hp = rawHealth,
        ConfirmedHp = Enumerable.Range(0, 4).Select(slot => stable[slot].Observe(rawHealth[slot], Environment.TickCount64)).ToArray(),
    }));
    if (sample + 1 < samples) Thread.Sleep(interval);
}
