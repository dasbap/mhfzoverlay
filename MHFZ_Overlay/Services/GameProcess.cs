using System.Diagnostics;
using System.Linq;

namespace MHFZ_Overlay.Services;

public static class GameProcess
{
    public static Process? Find()
    {
        return Process.GetProcessesByName("mhf").FirstOrDefault()
            ?? Process.GetProcessesByName("client").FirstOrDefault();
    }

    public static Process[] GetProcesses()
    {
        return Process.GetProcessesByName("mhf")
            .Concat(Process.GetProcessesByName("client"))
            .ToArray();
    }

    public static int GetId()
    {
        return Find()?.Id ?? 0;
    }
}
