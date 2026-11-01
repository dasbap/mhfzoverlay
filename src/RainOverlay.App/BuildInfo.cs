using System.Reflection;

namespace RainOverlay.App;
internal static class BuildInfo
{
    public static string FullVersion => typeof(BuildInfo).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "inconnue";
    public static string Version => FullVersion.Split('+')[0];
}
