namespace RainOverlay.Core;

using System.Collections.Generic;

public static class MonsterTargetPolicy
{
    private static readonly HashSet<int> SmallMonsterIds = new()
    {
        3, 4, 5, 9, 12, 13, 16, 19, 23, 24, 25, 30, 34, 35,
        56, 57, 61, 62, 63, 66, 69, 70, 73,
        10, 88, 97, 98, 102, 117, 124, 143
    };

    public static bool IsDisplayable(int monsterId) => monsterId > 0 && !SmallMonsterIds.Contains(monsterId);
}
