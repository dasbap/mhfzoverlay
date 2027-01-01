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

public sealed class PartyEquipmentMonitor
{
    private readonly Func<PartyEquipmentReading[]> read;
    private PartyEquipmentReading[] latest = Array.Empty<PartyEquipmentReading>();
    private long? sampled;
    public PartyEquipmentMonitor(Func<PartyEquipmentReading[]> read) => this.read = read;
    public PartyEquipmentReading[] Poll(long now, bool requested)
    {
        if (!requested) { latest = Array.Empty<PartyEquipmentReading>(); sampled = null; return latest; }
        if (sampled == null || now < sampled || now - sampled >= 500)
        {
            latest = read(); sampled = now;
        }
        return latest;
    }
}
