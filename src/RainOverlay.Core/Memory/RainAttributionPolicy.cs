namespace MHFZ_Overlay.Services.Memory;

public static class RainAttributionPolicy
{
    public static bool NeedsFreshCounters(RainPartyReader.Member?[] members, int? local, bool rosterGap)
    {
        if (rosterGap || members.Length != 4 || local is not (>= 0 and < 4) || members[local.Value] == null) return true;
        return members.Any(member => member is { Human: true } && member.NativeActor != local.Value);
    }
}
