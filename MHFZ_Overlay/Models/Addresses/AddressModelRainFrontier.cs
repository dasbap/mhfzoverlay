namespace MHFZ_Overlay.Models.Addresses;

using System;
using System.Globalization;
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
    private int roadQuest;
    private int roadFloor = -1;
    private long lastRoadHealthRead;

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

    public override bool HasMonster1
    {
        get
        {
            if (this.GetNotRoad()) return base.HasMonster1;
            this.ReadMonsterHp(0);
            return this.health[0].HasConfirmedValue && Environment.TickCount64 - this.lastRoadHealthRead <= 250;
        }
    }

    // The Road choices describe two possible encounters, not two loaded monsters.
    public override bool HasMonster2 => this.GetNotRoad() && base.HasMonster2;

    public override string Monster1MaxHP
    {
        get
        {
            if (this.GetNotRoad()) return base.Monster1MaxHP;
            this.ReadMonsterHp(0);
            int maximum = this.health[0].Maximum;
            return (ShowMonsterEHP() ? this.DisplayMonsterEHP(1, this.Monster1DefMult(), maximum) : maximum)
                .ToString(CultureInfo.InvariantCulture);
        }
    }

    private int ReadMonsterHp(int slot)
    {
        if (!this.GetNotRoad())
        {
            int quest = this.QuestID();
            int floor = this.RoadFloor();
            if (quest != this.roadQuest || floor != this.roadFloor)
            {
                foreach (var sample in this.health) sample.Reset();
                Array.Clear(this.lastRead, 0, this.lastRead.Length);
                this.CurrentMonster1MaxHP = 0;
                this.SelectedMonster = 0;
                this.lastRoadHealthRead = 0;
                this.roadQuest = quest;
                this.roadFloor = floor;
            }
        }
        else
        {
            this.roadQuest = 0;
            this.roadFloor = -1;
        }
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
        var value = HgeMonsterHealthReader.Read(memory.Read, this.engineBase, this.GetNotRoad() ? 0xE37DD38 : 0xE37DF18, slot);
        if (slot == 0 && value.HasValue) this.lastRoadHealthRead = now;
        return this.health[slot].Observe(value, now);
    }

}
