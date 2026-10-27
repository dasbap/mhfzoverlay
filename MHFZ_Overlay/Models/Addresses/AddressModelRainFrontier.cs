namespace MHFZ_Overlay.Models.Addresses;

using System;
using System.Globalization;
using System.Linq;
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
    private int roadMonster;
    private long lastRoadHealthRead;
    private RainHealthDamageSampler? companionSampler;
    private readonly ObservedPlayerDamagePublisher playerDamage = new ();
    private readonly PartyDamagePublisher partyDamage = new ();
    private long publishedUnassigned;
    private long publishedTeamEffects;
    private readonly ObservableCollection<ObservablePoint>[] companionPoints = { new (), new (), new () };
    private readonly ObservableCollection<ObservablePoint> unassignedPoints = new ();
    private LineSeries<ObservablePoint>? unassignedSeries;
    private readonly ObservableCollection<ObservablePoint> overallPoints = new ();
    private LineSeries<ObservablePoint>? overallSeries;
    private readonly List<LineSeries<ObservablePoint>> companionSeries = new ();
    private long lastCompanionRead;
    private int lastCompanionSecond = -1;
    private int companionQuest;

    public override bool HasCompanionDpsGraph => true;

    public override double GetCurrentQuestElapsedTimeInSeconds()
    {
        if (this.TimeDefInt() > 0) return base.GetCurrentQuestElapsedTimeInSeconds();
        if (this.companionSampler == null || this.companionQuest == 0
            || this.companionQuest != this.QuestID()) return 0;
        lock (this.companionSampler.Sync)
            return this.companionSampler.Tracker.SecondsSinceFirstDamage(Environment.TickCount64);
    }

    public override double CalculateDPS()
    {
        double elapsed = this.GetCurrentQuestElapsedTimeInSeconds();
        if (!double.IsFinite(elapsed) || elapsed <= 0 || this.companionSampler == null) return 0;
        lock (this.companionSampler.Sync)
            return this.companionSampler.Tracker.Dps(0, elapsed);
    }

    public override LiveChartsCore.Measure.LegendPosition CompanionDpsLegendPosition => LiveChartsCore.Measure.LegendPosition.Top;

    public override string CompanionDpsGraphStatus
    {
        get
        {
            string status = "DPS ≈ THP/s · last 5 seconds · observed HP loss";
            if (this.TimeDefInt() <= 0) status += " · time since first observed damage";
            if (this.companionSampler == null) return status;
            lock (this.companionSampler.Sync)
            {
                status += $" · Overall {this.companionSampler.Tracker.OverallDamage:N0} THP";
                long effects = this.companionSampler.Tracker.TeamEffectDamage;
                if (effects > 0) status += $" · confirmed DoT {effects:N0} THP";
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
        this.DamagePerSecondYAxes[0].Name = "DPS 5s (THP/s)";
        SKColor[] colors = { new (0xF9, 0xE2, 0xAF), new (0x89, 0xDC, 0xEB), new (0xCB, 0xA6, 0xF7) };
        for (int i = 0; i < 3; i++)
        {
            var series = new LineSeries<ObservablePoint>
            {
                Name = $"Companion {i + 1} ≈",
                Values = this.companionPoints[i],
                LineSmoothness = 0,
                GeometrySize = 3,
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
            GeometrySize = 3,
            GeometryFill = new SolidColorPaint(unknownColor),
            GeometryStroke = new SolidColorPaint(unknownColor),
            Stroke = new SolidColorPaint(unknownColor) { StrokeThickness = 1 },
            Fill = null,
            IsVisible = false,
        };
        this.DamagePerSecondSeries.Add(this.unassignedSeries);
        var overallColor = new SKColor(0xF5, 0xE0, 0xDC);
        this.overallSeries = new LineSeries<ObservablePoint>
        {
            Name = "Overall · observed HP loss",
            Values = this.overallPoints,
            LineSmoothness = 0,
            GeometrySize = 3,
            GeometryFill = new SolidColorPaint(overallColor),
            GeometryStroke = new SolidColorPaint(overallColor),
            Stroke = new SolidColorPaint(overallColor) { StrokeThickness = 2 },
            Fill = null,
            IsVisible = false,
        };
        this.DamagePerSecondSeries.Add(this.overallSeries);
        this.companionSampler = new RainHealthDamageSampler(this.processId, this.engineBase);
    }

    public override void StopCompanionDpsSampling() => this.companionSampler?.Dispose();

    public override string ObservedLocalPlayerName
    {
        get
        {
            if (this.companionSampler == null) return "Vous";
            lock (this.companionSampler.Sync)
                return this.companionSampler.Members[0]?.Name ?? "Vous";
        }
    }

    public override int? CollectObservedPlayerDamage()
    {
        if (this.companionSampler == null || this.companionQuest == 0
            || this.companionQuest != this.QuestID()) return 0;
        lock (this.companionSampler.Sync)
            return this.playerDamage.Collect(this.companionSampler.Tracker.Damage[0],
                this.TimeInt(), this.DamageDealtDictionary);
    }

    public override IEnumerable<(int Actor, string Name, int Damage)> CollectObservedPartyDamage()
    {
        var result = new List<(int Actor, string Name, int Damage)>();
        if (this.companionSampler == null || this.companionQuest == 0
            || this.companionQuest != this.QuestID()) return result;
        lock (this.companionSampler.Sync)
            for (int actor = 1; actor < 4; actor++)
            {
                int damage = this.partyDamage.Collect(actor, this.companionSampler.Tracker.Damage[actor]);
                if (damage > 0 && this.companionSampler.Human[actor - 1])
                    result.Add((actor, this.companionSampler.Names[actor - 1] ?? $"Player {actor}", damage));
            }
        return result;
    }

    public override int CollectObservedUnassignedDamage()
    {
        if (this.companionSampler == null || this.companionQuest == 0
            || this.companionQuest != this.QuestID()) return 0;
        lock (this.companionSampler.Sync)
        {
            long total = this.companionSampler.Tracker.UnassignedDamage;
            if (total < this.publishedUnassigned) this.publishedUnassigned = 0;
            int delta = (int)Math.Min(int.MaxValue, total - this.publishedUnassigned);
            this.publishedUnassigned += delta;
            return delta;
        }
    }

    public override int CollectObservedTeamEffectDamage()
    {
        if (this.companionSampler == null || this.companionQuest == 0
            || this.companionQuest != this.QuestID()) return 0;
        lock (this.companionSampler.Sync)
        {
            long total = this.companionSampler.Tracker.TeamEffectDamage;
            if (total < this.publishedTeamEffects) this.publishedTeamEffects = 0;
            int delta = (int)Math.Min(int.MaxValue, total - this.publishedTeamEffects);
            this.publishedTeamEffects += delta;
            return delta;
        }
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
        int[] ids = this.GetNotRoad()
            ? new[] { this.LargeMonster1ID(), this.LargeMonster2ID(), this.LargeMonster3ID(), this.LargeMonster4ID() }
            : new[] { this.RoadSelectedMonster() == 0 ? this.LargeMonster1ID() : this.LargeMonster2ID(), 0, 0, 0 };
        if (this.companionSampler == null) return;
        this.companionSampler.Configure(quest, this.GetNotRoad() ? -1 : this.RoadFloor(),
            this.GetNotRoad() ? 0xE37DD38 : 0xE37DF18, ids);
        // Rain can leave the initial timer unset (observed on Raviente).
        // HP observations and floating numbers do not need a DPS denominator.
        double elapsed = this.GetCurrentQuestElapsedTimeInSeconds();
        if (!double.IsFinite(elapsed) || elapsed <= 0) return;
        lock (this.DamagePerSecondSync)
        lock (this.companionSampler.Sync)
        {
            var rates = this.companionSampler.Tracker.RecentDps(now);
            if (this.DamagePerSecondSeries.Count > 0)
            {
                string localName = this.companionSampler.Members[0]?.Name ?? "You";
                this.DamagePerSecondSeries[0].Name = $"{localName} ≈ {rates[0]:0.00} THP/s";
            }
            var present = this.companionSampler.Present;
            for (int i = 0; i < 3; i++)
            {
                this.companionSeries[i].IsVisible = present[i] || this.companionPoints[i].Count > 0;
                if (present[i])
                {
                    string name = this.companionSampler.Names[i] ?? $"Companion {i + 1}";
                    this.companionSeries[i].Name = $"{name} ≈ {rates[i + 1]:0.00} THP/s";
                }
            }
            int second = (int)elapsed;
            if (second == this.lastCompanionSecond) return;
            this.lastCompanionSecond = second;
            this.DamagePerSecondCollection.Add(new ObservablePoint(elapsed, rates[0]));
            if (this.overallSeries != null && this.companionSampler.Tracker.OverallDamage > 0)
            {
                this.overallSeries.IsVisible = true;
                this.overallSeries.Name = $"Overall · {rates.Sum():0.00} THP/s";
                this.overallPoints.Add(new ObservablePoint(elapsed, rates.Sum()));
            }
            for (int i = 0; i < 3; i++)
                if (present[i] || this.companionPoints[i].Count > 0)
                    this.companionPoints[i].Add(new ObservablePoint(elapsed, rates[i + 1]));
            if (this.unassignedSeries != null && this.companionSampler.Tracker.UnassignedDamage > 0)
            {
                this.unassignedSeries.IsVisible = true;
                this.unassignedSeries.Name = $"Unassigned · {rates[4]:0.00} THP/s";
                this.unassignedPoints.Add(new ObservablePoint(elapsed, rates[4]));
            }
        }
    }

    public override void ClearCompanionDpsGraph()
    {
        this.companionSampler?.Reset();
        this.DamagePerSecondCollection.Clear();
        this.playerDamage.Reset();
        this.partyDamage.Reset();
        this.publishedUnassigned = 0;
        this.publishedTeamEffects = 0;
        this.DamageDealtDictionary.Clear();
        this.DPS = 0;
        if (this.DamagePerSecondSeries.Count > 0) this.DamagePerSecondSeries[0].Name = "You ≈ 0.0 THP/s";
        this.unassignedPoints.Clear();
        this.overallPoints.Clear();
        if (this.overallSeries != null) this.overallSeries.IsVisible = false;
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

    public override int LargeMonster1ID() => this.GetNotRoad() ? this.LoadedMonsterId(0xE37DD38, 0) : this.LoadedRoadMonsterId();

    public override int LargeMonster2ID() => this.GetNotRoad() ? this.LoadedMonsterId(0xE37DD38, 1) : this.LoadedRoadMonsterId();

    public override int LargeMonster3ID() => this.GetNotRoad() ? this.LoadedMonsterId(0xE37DD38, 2) : base.LargeMonster3ID();

    public override int LargeMonster4ID() => this.GetNotRoad() ? this.LoadedMonsterId(0xE37DD38, 3) : base.LargeMonster4ID();

    private int LoadedRoadMonsterId() => this.LoadedMonsterId(0xE37DF18, 0);

    private int LoadedMonsterId(long root, int slot)
    {
        using var memory = new ReadOnlyProcessMemory(this.processId);
        // Raviente can leave the legacy quest species table entirely zero.
        return RainLoadedMonsterReader.ReadId(memory.Read, this.engineBase, root, slot);
    }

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
            int monster = this.LoadedRoadMonsterId();
            if (quest != this.roadQuest || floor != this.roadFloor || monster != this.roadMonster)
            {
                foreach (var sample in this.health) sample.Reset();
                Array.Clear(this.lastRead, 0, this.lastRead.Length);
                this.CurrentMonster1MaxHP = 0;
                this.SelectedMonster = 0;
                this.lastRoadHealthRead = 0;
                this.roadQuest = quest;
                this.roadFloor = floor;
                this.roadMonster = monster;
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
