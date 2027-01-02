namespace RainOverlay.Core;

/// <summary>One sampler independent of UI rendering. Supplied reads can be simulated.</summary>
public sealed class SnapshotPump : IDisposable
{
    public const int IntervalMilliseconds = 50;
    private readonly CancellationTokenSource cancellation = new();
    private OverlaySnapshot latest = OverlaySnapshot.Empty("Échantillonnage en cours…");
    private long sampledAt;
    private int stopped;
    public Task Completion { get; }
    public SnapshotPump(Func<OverlaySnapshot> poll, Action<Exception>? failed = null)
    {
        Completion = Task.Run(async () =>
        {
            try
            {
                using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(IntervalMilliseconds));
                while (!cancellation.IsCancellationRequested)
                {
                    var snapshot = poll(); // One worker: callbacks cannot overlap.
                    if (cancellation.IsCancellationRequested) break;
                    Volatile.Write(ref latest, snapshot);
                    Interlocked.Exchange(ref sampledAt, Environment.TickCount64);
                    if (!await timer.WaitForNextTickAsync(cancellation.Token).ConfigureAwait(false)) break;
                }
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
            catch (Exception ex)
            {
                Volatile.Write(ref latest, OverlaySnapshot.Empty("Lecture arrêtée après erreur : " + ex.Message));
                try { failed?.Invoke(ex); }
                catch { /* Cleanup failures must not restart sampling. */ }
            }
            finally { cancellation.Dispose(); }
        });
    }
    public OverlaySnapshot Latest => LatestAt(Environment.TickCount64);
    internal OverlaySnapshot LatestAt(long now) => Volatile.Read(ref stopped) != 0 ? OverlaySnapshot.Empty("Lecture arrêtée.")
        : now - Interlocked.Read(ref sampledAt) > 1000
        ? OverlaySnapshot.Empty("Lecture indisponible ou en retard.") : Volatile.Read(ref latest);
    public void Dispose()
    {
        Interlocked.Exchange(ref stopped, 1);
        try { cancellation.Cancel(); }
        catch (ObjectDisposedException) { }
    }
}
