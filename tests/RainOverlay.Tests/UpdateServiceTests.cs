using RainOverlay.App;
using Xunit;

namespace RainOverlay.Tests;

public sealed class UpdateServiceTests
{
    [Fact]
    public void InstallerArgumentsUseExistingInstallationDirectoryAndSilentUpgrade()
    {
        string path = Path.Combine(Path.GetTempPath(), "RainOverlay", "Existing Install");
        string arguments = UpdateService.BuildInstallerArguments(path);
        Assert.Contains("/SILENT", arguments);
        Assert.Contains("/SUPPRESSMSGBOXES", arguments);
        Assert.Contains("/NORESTART", arguments);
        Assert.Contains($"/DIR=\"{Path.GetFullPath(path)}\"", arguments);
    }
}
