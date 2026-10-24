namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Threading;

/// <summary>Fast, read-only sampling independent of the UI refresh rate.</summary>
public sealed class RainHealthDamageSampler : IDisposable
{
    private readonly ReadOnlyProcessMemory memory;
    private readonly long engine;
    private readonly Timer timer;
    private bool disposed;
    private int quest, floor = -1;
    private long root;
    private int[] monsters = Array.Empty<int>();
    private long lastRosterRead;
    public object Sync { get; } = new ();
    public ObservedHealthDamageTracker Tracker { get; } = new ();
    public bool[] Present { get; } = new bool[3];
    public string?[] Names { get; } = new string?[3];

    public RainHealthDamageSampler(int processId, long engine)
    {
        this.memory = new ReadOnlyProcessMemory(processId);
        this.engine = engine;
        this.timer = new Timer(this.Poll, null, 0, 10);
    }

    public void Configure(int quest, int floor, long root, int[] monsters)
    {
        lock (this.Sync)
        {
            if (this.quest != quest) this.Reset();
            else if (this.floor != floor) this.Tracker.NewEncounter();
            this.quest = quest;
            this.floor = floor;
            this.root = root;
            this.monsters = (int[])monsters.Clone();
        }
    }

    public void Reset()
    {
        lock (this.Sync)
        {
            this.quest = 0;
            this.floor = -1;
            this.Tracker.Reset();
            Array.Clear(this.Present, 0, 3);
            Array.Clear(this.Names, 0, 3);
            this.lastRosterRead = 0;
        }
    }

    public void Dispose()
    {
        lock (this.Sync)
        {
            this.disposed = true;
            this.timer.Dispose();
            this.memory.Dispose();
        }
    }

    private void Poll(object? state)
    {
        // Skip overlapping callbacks instead of queuing work during loading.
        if (!Monitor.TryEnter(this.Sync)) return;
        try
        {
            if (this.disposed || this.quest == 0) return;
            var questBytes = this.memory.Read(this.engine + 0xEBEE53C, 2);
            if (questBytes == null || BitConverter.ToUInt16(questBytes, 0) != this.quest) return;
            long now = Environment.TickCount64;
            var context = this.memory.Read(this.engine + 0xE7FFF3C, 4);
            if (context == null) return;
            var local = this.memory.Read(BitConverter.ToUInt32(context, 0) + 0x23F8L, 1);
            if (local == null) return;
            if (now - this.lastRosterRead >= 500)
            {
                this.lastRosterRead = now;
                for (int i = 0; i < 3; i++)
                {
                    this.Present[i] = RainCompanionDamageReader.IsCompanion(this.memory.Read, this.engine, i + 1, local[0]);
                    if (this.Present[i]) this.Names[i] = RainCompanionDamageReader.ReadName(this.memory.Read, this.engine, i + 1);
                }
            }
            for (int slot = 0; slot < this.monsters.Length && slot < 4; slot++)
            {
                if (this.monsters[slot] == 0) continue;
                var sample = RainHealthDamageReader.Read(this.memory.Read, this.engine, this.root, slot);
                if (sample == null) continue;
                int? actor = sample.Actor;
                if (actor == local[0]) actor = 0;
                else if (actor.HasValue && (actor == 0 || !this.Present[actor.Value - 1])) actor = null;
                this.Tracker.Observe(sample.Entity, this.monsters[slot], sample.Health, actor, sample.Counters, now);
            }
        }
        finally { Monitor.Exit(this.Sync); }
    }
}
