namespace MHFZ_Overlay.Models.Addresses;

using System;
using global::Memory;
using MHFZ_Overlay.Services;
using MHFZ_Overlay.Services.Memory;

/// <summary>Known Rain HGE layout; decodes HP without the legacy injected hook.</summary>
public sealed class AddressModelRainFrontier : AddressModelHGE
{
    private readonly int processId;
    private readonly long engineBase;
    private readonly StableHealthSample[] health = { new (), new (), new (), new () };
    private readonly long[] lastRead = new long[4];

    public AddressModelRainFrontier(Mem memory, GameMemoryProfile profile, int processId)
        : base(memory, profile)
    {
        if (!profile.IsRainFrontier || !profile.LegacyOffsetsValidated || !profile.IsHighGradeEdition)
            throw new ArgumentException("A validated Rain HGE profile is required.", nameof(profile));
        this.processId = processId;
        this.engineBase = profile.EngineBaseAddress;
    }

    public override int Monster1HPInt() => this.ReadMonsterHp(0);

    public override int Monster2HPInt() => this.ReadMonsterHp(1);

    public override int Monster3HPInt() => this.ReadMonsterHp(2);

    public override int Monster4HPInt() => this.ReadMonsterHp(3);

    private int ReadMonsterHp(int slot)
    {
        if (this.QuestID() == 0 || (slot switch
            {
                0 => this.LargeMonster1ID(),
                1 => this.LargeMonster2ID(),
                2 => this.LargeMonster3ID(),
                _ => this.LargeMonster4ID(),
            }) == 0)
        {
            this.health[slot].Reset();
            return 0;
        }
        long now = Environment.TickCount64;
        if (now - this.lastRead[slot] < 10)
            return this.health[slot].Value;
        this.lastRead[slot] = now;
        using var memory = new ReadOnlyProcessMemory(this.processId);
        return this.health[slot].Observe(HgeMonsterHealthReader.Read(memory.Read, this.engineBase, this.GetNotRoad() ? 0xE37DD38 : 0xE37DF18, slot), now);
    }

}
