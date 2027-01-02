using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;

public class SnapshotPumpTests
{
    [Fact]
    public async Task SlowReadsNeverOverlapAndStopFinishesWithoutRestarting()
    {
        int active = 0, maximum = 0, calls = 0;
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var pump = new SnapshotPump(() =>
        {
            maximum = Math.Max(maximum, Interlocked.Increment(ref active));
            Thread.Sleep(25); // Simulated slow memory, deliberately longer than the 10 ms period.
            Interlocked.Decrement(ref active);
            if (Interlocked.Increment(ref calls) >= 4) reached.TrySetResult();
            return OverlaySnapshot.Empty("simulated");
        });
        await reached.Task.WaitAsync(TimeSpan.FromSeconds(5));
        pump.Dispose();
        await pump.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, maximum);
        Assert.Equal(0, active);
        Assert.Empty(pump.Latest.Monsters);
        Assert.Equal("Lecture arrêtée.", pump.Latest.Status);
    }

    [Fact]
    public async Task UiReadsDoNotTriggerSamplingAndDisposeDoesNotPublishAnInFlightSnapshot()
    {
        int calls = 0;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        using var pump = new SnapshotPump(() =>
        {
            Interlocked.Increment(ref calls); entered.TrySetResult();
            release.Wait(TimeSpan.FromSeconds(5));
            return new OverlaySnapshot("obsolete", new[] { new MonsterReading(0, 21, 1, 1000, null, 0, null) }, Array.Empty<PartyReading>());
        });
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            for (int i = 0; i < 100; i++) Assert.Empty(pump.Latest.Monsters);
            Assert.Equal(1, calls);
            pump.Dispose();
        }
        finally { release.Set(); }
        await pump.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Empty(pump.Latest.Monsters);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task AStalledReadCannotKeepPreviouslyVisibleValuesFreshForever()
    {
        int calls = 0;
        var blocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        using var pump = new SnapshotPump(() =>
        {
            if (Interlocked.Increment(ref calls) > 1) { blocked.TrySetResult(); release.Wait(TimeSpan.FromSeconds(5)); }
            return new OverlaySnapshot("fresh", new[] { new MonsterReading(0, 21, 1, 1000, null, 0, null) }, Array.Empty<PartyReading>());
        });
        try
        {
            await blocked.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Single(pump.Latest.Monsters);
            Assert.Single(pump.LatestAt(Environment.TickCount64 + 500).Monsters);
            Assert.Empty(pump.LatestAt(Environment.TickCount64 + 1500).Monsters);
            pump.Dispose();
        }
        finally { release.Set(); }
        await pump.Completion.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task FailedReadStopsTheWorkerAndReportsOnce()
    {
        int calls = 0, failures = 0;
        using var pump = new SnapshotPump(() =>
        {
            Interlocked.Increment(ref calls);
            throw new InvalidOperationException("simulated closed memory");
        }, _ => Interlocked.Increment(ref failures));
        await pump.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, calls); Assert.Equal(1, failures);
        Assert.Empty(pump.Latest.Monsters);
    }
}
