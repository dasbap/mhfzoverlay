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
byte? U8(long address) { var b = memory.Read(address, 1); return b == null ? null : b[0]; }
bool IsRoad() => U8(engineBase + 0xDCD4490) > 0;
long EntityRoot() => IsRoad() ? 0xE37DF18 : 0xE37DD38;
byte? MonsterId(int slot) => IsRoad()
    ? slot < 2 ? U8(engineBase + (slot == 0 ? 0xDCD4478 : 0xDCD4498)) : null
    : U8(engineBase + 0x1BEF3D9 + slot);
float? Defense(int slot)
{
    var entity = HgeMonsterHealthReader.FindEntity(memory.Read, engineBase, EntityRoot(), slot);
    if (entity == null) return null;
    var bytes = memory.Read(entity.Value + 0x89C, 4);
    if (bytes == null) return null;
    float value = BitConverter.ToSingle(bytes, 0);
    return float.IsFinite(value) ? value : null;
}
int? Hp(int slot)
{
    var monsterId = MonsterId(slot);
    if (U16(engineBase + 0xEBEE53C) == 0 || monsterId is null or 0) return null;
    return HgeMonsterHealthReader.Read(memory.Read, engineBase, EntityRoot(), slot);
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
        Road = IsRoad(), RoadFloorRaw = U16(engineBase + 0xE87FAF0), RoadSelection = U8(engineBase + 0xE87FB04),
        MonsterIds = Enumerable.Range(0, 4).Select(MonsterId).ToArray(),
        DefenseMultipliers = Enumerable.Range(0, 2).Select(Defense).ToArray(),
        Damage = U16(engineBase + 0xE8DCF18), Hits = U16(engineBase + 0xECB2DC6),
        Timer = U32(engineBase + 0xE7FE170), TimeLimit = U32(engineBase + 0x2AFA820),
        Hp = rawHealth,
        ConfirmedHp = Enumerable.Range(0, 4).Select(slot => stable[slot].Observe(rawHealth[slot], Environment.TickCount64)).ToArray(),
    }));
    if (sample + 1 < samples) Thread.Sleep(interval);
}
