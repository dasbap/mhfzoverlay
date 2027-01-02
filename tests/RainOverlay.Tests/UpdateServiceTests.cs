using RainOverlay.App;
using Xunit;

namespace RainOverlay.Tests;

public sealed class UpdateServiceTests
{
    [Fact]
    public void ParseSha256DigestAcceptsGitHubDigest()
    {
        const string hash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        Assert.Equal(hash, UpdateService.ParseSha256Digest("sha256:" + hash));
    }

    [Fact]
    public void ParseSha256TextReadsChecksumFile()
    {
        const string hash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        Assert.Equal(hash, UpdateService.ParseSha256Text(hash + "  RainOverlay-Setup.exe"));
    }

    [Fact]
    public void ParseSha256DigestRejectsInvalidValue()
    {
        Assert.Null(UpdateService.ParseSha256Digest("sha256:invalid"));
    }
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