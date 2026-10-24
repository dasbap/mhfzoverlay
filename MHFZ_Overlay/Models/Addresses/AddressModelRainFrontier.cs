namespace MHFZ_Overlay.Models.Addresses;

using System;
using System.Globalization;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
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
    private RainHealthDamageSampler? companionSampler;
    private readonly ObservedPlayerDamagePublisher playerDamage = new ();
    private readonly ObservableCollection<ObservablePoint>[] companionPoints = { new (), new (), new () };
    private readonly ObservableCollection<ObservablePoint> unassignedPoints = new ();
    private LineSeries<ObservablePoint>? unassignedSeries;
    private readonly List<LineSeries<ObservablePoint>> companionSeries = new ();
    private long lastCompanionRead;
    private int lastCompanionSecond = -1;
    private int companionQuest;

    public override bool HasCompanionDpsGraph => true;

    public override LiveChartsCore.Measure.LegendPosition CompanionDpsLegendPosition => LiveChartsCore.Measure.LegendPosition.Top;

    public override string CompanionDpsGraphStatus
    {
        get
        {
            string status = "DPS ≈ THP/s · observed HP loss";
            if (this.companionSampler == null) return status;
            lock (this.companionSampler.Sync)
            {
                long unknown = this.companionSampler.Tracker.UnassignedDamage;
                if (unknown > 0) status += $" · {unknown:N0} THP unassigned";
                if (this.companionSampler.Tracker.PartialHistory) status += " · partial history";
            }
            return status;
        }
    }

    public override void InitializeCompanionDpsGraph()
    {
        if (this.companionSeries.Count > 0) return;
        SKColor[] colors = { new (0xF9, 0xE2, 0xAF), new (0x89, 0xDC, 0xEB), new (0xCB, 0xA6, 0xF7) };
        for (int i = 0; i < 3; i++)
        {
            var series = new LineSeries<ObservablePoint>
            {
                Name = $"Companion {i + 1} ≈",
                Values = this.companionPoints[i],
                LineSmoothness = 0,
                GeometrySize = 0,
                GeometryFill = new SolidColorPaint(colors[i]),
                GeometryStroke = new SolidColorPaint(colors[i]),
                Stroke = new SolidColorPaint(colors[i]) { StrokeThickness = 2 },
                Fill = null,
                IsVisible = false,
            };
            this.companionSeries.Add(series);
            this.DamagePerSecondSeries.Add(series);
        }
        var unknownColor = new SKColor(0xA6, 0xAD, 0xC8);
        this.unassignedSeries = new LineSeries<ObservablePoint>
        {
            Name = "Unassigned",
            Values = this.unassignedPoints,
            LineSmoothness = 0,
            GeometrySize = 0,
            GeometryFill = new SolidColorPaint(unknownColor),
            GeometryStroke = new SolidColorPaint(unknownColor),
            Stroke = new SolidColorPaint(unknownColor) { StrokeThickness = 1 },
            Fill = null,
            IsVisible = false,
        };
        this.DamagePerSecondSeries.Add(this.unassignedSeries);
        this.companionSampler = new RainHealthDamageSampler(this.processId, this.engineBase);
    }

    public override void StopCompanionDpsSampling() => this.companionSampler?.Dispose();

    public override int? CollectObservedPlayerDamage()
    {
        if (this.companionSampler == null || this.companionQuest == 0
            || this.companionQuest != this.QuestID()) return 0;
        lock (this.companionSampler.Sync)
            return this.playerDamage.Collect(this.companionSampler.Tracker.Damage[0],
                this.TimeInt(), this.DamageDealtDictionary);
    }

    public override void UpdateCompanionDpsGraph()
    {
        long now = Environment.TickCount64;
        if (now - this.lastCompanionRead < 100 || this.companionSeries.Count != 3) return;
        this.lastCompanionRead = now;
        int quest = this.QuestID();
        if (quest == 0)
        {
            // Abandoning a quest can leave QuestState nonzero at Mezeporta.
            // Clear this chart independently of the older quest-logging reset.
            if (this.companionQuest != 0)
                lock (this.DamagePerSecondSync)
                {
                    this.DamagePerSecondCollection.Clear();
                    this.ClearCompanionDpsGraph();
                }
            return;
        }
        if (this.companionQuest != quest)
            lock (this.DamagePerSecondSync)
            {
                this.ClearCompanionDpsGraph();
                this.companionQuest = quest;
            }
        if (this.QuestState() != 0) return;
        double elapsed = this.GetCurrentQuestElapsedTimeInSeconds();
        if (!double.IsFinite(elapsed) || elapsed <= 0) return;
        int[] ids = this.GetNotRoad()
            ? new[] { this.LargeMonster1ID(), this.LargeMonster2ID(), this.LargeMonster3ID(), this.LargeMonster4ID() }
            : new[] { this.RoadSelectedMonster() == 0 ? this.LargeMonster1ID() : this.LargeMonster2ID(), 0, 0, 0 };
        if (this.companionSampler == null) return;
        this.companionSampler.Configure(quest, this.GetNotRoad() ? -1 : this.RoadFloor(),
            this.GetNotRoad() ? 0xE37DD38 : 0xE37DF18, ids);
        lock (this.DamagePerSecondSync)
        lock (this.companionSampler.Sync)
        {
            var present = this.companionSampler.Present;
            for (int i = 0; i < 3; i++)
            {
                this.companionSeries[i].IsVisible = present[i] || this.companionPoints[i].Count > 0;
                if (present[i])
                {
                    string name = this.companionSampler.Names[i] ?? $"Companion {i + 1}";
                    this.companionSeries[i].Name = name + " ≈";
                }
            }
            int second = (int)elapsed;
            if (second == this.lastCompanionSecond) return;
            this.lastCompanionSecond = second;
            for (int i = 0; i < 3; i++)
                if (present[i] || this.companionPoints[i].Count > 0)
                    this.companionPoints[i].Add(new ObservablePoint(elapsed, this.companionSampler.Tracker.Dps(i + 1, elapsed)));
            if (this.unassignedSeries != null && this.companionSampler.Tracker.UnassignedDamage > 0)
            {
                this.unassignedSeries.IsVisible = true;
                this.unassignedPoints.Add(new ObservablePoint(elapsed, this.companionSampler.Tracker.UnassignedDamage / elapsed));
            }
        }
    }

    public override void ClearCompanionDpsGraph()
    {
        this.companionSampler?.Reset();
        this.playerDamage.Reset();
        this.DamageDealtDictionary.Clear();
        this.DPS = 0;
        this.unassignedPoints.Clear();
        if (this.unassignedSeries != null) this.unassignedSeries.IsVisible = false;
        this.companionQuest = 0;
        this.lastCompanionSecond = -1;
        for (int i = 0; i < 3; i++)
        {
            this.companionPoints[i].Clear();
            if (i < this.companionSeries.Count) this.companionSeries[i].IsVisible = false;
            if (i < this.companionSeries.Count) this.companionSeries[i].Name = $"Companion {i + 1} ≈";
        }
    }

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
