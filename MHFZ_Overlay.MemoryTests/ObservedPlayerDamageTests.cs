namespace MHFZ_Overlay.MemoryTests;

using System.Collections.Generic;
using System.Linq;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class ObservedPlayerDamageTests
{
    [Fact]
    public void CapturedReflectLossesEnterPlayerHistoryOnceWithoutNativeDamage()
    {
        var tracker = new ObservedHealthDamageTracker();
        var publisher = new ObservedPlayerDamagePublisher();
        var history = new Dictionary<int, int>();
        ushort[] counters = new ushort[4];
        tracker.Observe(1, 76, 29960, null, counters, 0);
        tracker.Observe(1, 76, 29960, null, counters, 30);
        int hp = 29960;
        int[] losses = { 159, 170, 155, 181, 136, 136 };
        for (int i = 0; i < losses.Length; i++)
        {
            hp -= losses[i];
            tracker.Observe(1, 76, hp, 0, counters, 100 + i * 100);
            tracker.Observe(1, 76, hp, 0, counters, 135 + i * 100);
            Assert.Equal(losses[i], publisher.Collect(tracker.Damage[0], 90000 - i, history));
            Assert.Equal(0, publisher.Collect(tracker.Damage[0], 90000 - i, history));
        }
        Assert.Equal(29023, hp);
        Assert.Equal(937, history.Values.Sum());
        Assert.Equal(0, tracker.UnassignedDamage);
    }

    [Fact]
    public void OrdinaryAttacksAndReflectShareOneTotalWhileBotsAndUnknownDamageStaySeparate()
    {
        var tracker = new ObservedHealthDamageTracker();
        var publisher = new ObservedPlayerDamagePublisher();
        var history = new Dictionary<int, int>();
        ushort[] counters = new ushort[4];
        tracker.Observe(1, 76, 30000, null, counters, 0);
        tracker.Observe(1, 76, 30000, null, counters, 30);
        int hp = 30000;
        long now = 100;
        foreach (var hit in new[] { (Loss: 51, Actor: (int?)0), (Loss: 159, Actor: (int?)0),
            (Loss: 100, Actor: (int?)1), (Loss: 288, Actor: (int?)null) })
        {
            hp -= hit.Loss;
            tracker.Observe(1, 76, hp, hit.Actor, counters, now);
            tracker.Observe(1, 76, hp, hit.Actor, counters, now + 35);
            publisher.Collect(tracker.Damage[0], 80000, history);
            now += 100;
        }
        Assert.Equal(210, history[80000]);
        Assert.Equal(100, tracker.Damage[1]);
        Assert.Equal(288, tracker.UnassignedDamage);
        Assert.Equal(0, publisher.Collect(tracker.Damage[0], 79999, history));
    }

    [Fact]
    public void QuestResetAllowsTheSameTimeKeyWithoutCarryingOldDamage()
    {
        var publisher = new ObservedPlayerDamagePublisher();
        var history = new Dictionary<int, int>();
        publisher.Collect(937, 89000, history);
        publisher.Reset();
        history.Clear();
        Assert.Equal(0, publisher.Collect(0, 89000, history));
        Assert.Equal(159, publisher.Collect(159, 89000, history));
        Assert.Equal(159, history.Values.Sum());
    }
}
