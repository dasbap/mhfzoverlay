namespace RainOverlay.Core;

using System;
using System.IO;
using MHFZ_Overlay.Services.Memory;

public static class DamageAttributionProbe
{
    private static readonly object Gate = new();

    public static void Record(long milliseconds, int monsterSlot, int monsterId, long entity, int health,
        int? rawActor, int? logicalActor, int? localActor, ushort[] counters, bool requireContribution,
        bool rosterGap, RainIceAgeDamageReader.Sample? deferredSample, ObservedIceAgeDamage.Evidence deferred,
        ObservedTonfaBlast.Evidence tonfa, long unassignedDelta)
    {
        if (unassignedDelta <= 0) return;
        string line = $"{DateTimeOffset.Now:O} ms={milliseconds} monsterSlot={monsterSlot} monsterId={monsterId} entity=0x{entity:X8} hp={health} loss={unassignedDelta} rawActor={rawActor?.ToString() ?? "null"} logicalActor={logicalActor?.ToString() ?? "null"} localActor={localActor?.ToString() ?? "null"} counters=[{string.Join(',', counters)}] requireContribution={requireContribution} rosterGap={rosterGap} deferredRaw={deferredSample?.RawDamage.ToString() ?? "null"} deferredOwner={deferredSample?.NativeActor?.ToString() ?? "null"} deferredConsumed={deferred.Consumed} deferredPeriodic={deferred.IsPeriodicDamage} tonfaConfirmed={tonfa.Confirmed}";
        lock (Gate)
        {
            try
            {
                string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MHFZ Overlay", "diagnostics");
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, "damage-attribution-probe.log"), line + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
