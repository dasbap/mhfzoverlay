namespace RainOverlay.Core;

public static class LobbyEquipmentResolver
{
    public static EquipmentReading Resolve(string name, EquipmentReading decoded,
        IEnumerable<PartyEquipmentReading> nativeReadings)
    {
        var computed = EquipmentSkillCatalog.Enrich(decoded);
        var native = nativeReadings.FirstOrDefault(member =>
            string.Equals(member.Name, name, StringComparison.OrdinalIgnoreCase));
        if (native == null) return computed;
        return native.Equipment with
        {
            ActiveSkills = native.Equipment.ActiveSkills is { Length: > 0 }
                ? native.Equipment.ActiveSkills : computed.ActiveSkills,
            AutomaticSkills = native.Equipment.AutomaticSkills is { Length: > 0 }
                ? native.Equipment.AutomaticSkills : computed.AutomaticSkills,
            ZenithSkills = computed.ZenithSkills
        };
    }
}
