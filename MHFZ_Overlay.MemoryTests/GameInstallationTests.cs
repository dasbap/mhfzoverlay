namespace MHFZ_Overlay.MemoryTests;

using System;
using System.IO;
using System.Linq;
using MHFZ_Overlay.Services;
using Xunit;

public class GameInstallationTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void HashesUseOnlyFilesPresentInThatArchitecture(bool rain, bool hge)
    {
        var directory = Path.Combine(Path.GetTempPath(), "mhfz-files-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string exe = rain ? "client.exe" : "mhf.exe";
            string engine = rain ? "client.dll" : hge ? "mhfo-hd.dll" : "mhfo.dll";
            File.WriteAllText(Path.Combine(directory, exe), "executable");
            File.WriteAllText(Path.Combine(directory, engine), "engine");
            var hashes = GameInstallationFiles.GetHashes(directory);
            Assert.Equal(64, hashes.Executable.Length);
            Assert.Equal(64, (hge ? hashes.HighGradeEngine : hashes.MainEngine).Length);
            Assert.Empty(hge ? hashes.MainEngine : hashes.HighGradeEngine);
            var required = GameInstallationFiles.RequiredFiles(directory);
            Assert.Contains(Path.Combine(directory, engine), required);
            Assert.DoesNotContain(required, path => path.EndsWith(rain ? "mhfo.dll" : "client.dll", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(directory)) File.Delete(file);
            Directory.Delete(directory);
        }
    }
}
