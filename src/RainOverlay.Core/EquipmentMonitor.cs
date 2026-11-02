namespace RainOverlay.Core;

/// <summary>Menu-only acquisition. Missing reads replace the previous loadout.</summary>
public sealed class EquipmentMonitor
{
    private readonly Func<EquipmentReading?> read;
    private EquipmentReading? latest;
    private long? sampled;
    public EquipmentMonitor(Func<EquipmentReading?> read) => this.read = read;
    public EquipmentReading? Poll(long now, bool requested)
    {
        if (!requested) { latest = null; sampled = null; return null; }
        if (sampled == null || now < sampled || now - sampled >= 500)
        {
            latest = read(); sampled = now;
        }
        return latest;
    }
}
