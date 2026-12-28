using System.IO.Compression;
using System.Runtime.Versioning;

using Listomato.Desktop.Service.UpdateServ;

using Microsoft.Extensions.Logging.Abstractions;

using Velopack.Locators;

namespace Listomato.Tests.Desktop;

/// <summary>A copy installed with the Windows setup, which gets the portable zip of a newer release.</summary>
[SupportedOSPlatform("windows")]
public sealed class VelopackAppInstallationTests : IDisposable
{
    private const string AppId = "Listomato";
    private const string Channel = "win-x64";

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("listomato-tests");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public async Task PrepareUpdate_PortableZipOfANewerRelease_LeavesOnlyItsPackageAndItsUpdater()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only the Windows setup installs copies that update themselves.");
        var installation = CreateInstallation();
        File.WriteAllText(Path.Combine(PackagesPath, "Listomato-1.0.0-full.nupkg"), "the installed version");

        await installation.PrepareUpdateAsync(CreatePortableZip("1.1.0", Channel), "1.1.0", TestContext.Current.CancellationToken);

        Assert.Equal("1.1.0", installation.PreparedVersion);
        Assert.Equal(["Listomato-1.1.0-full.nupkg"], Directory.GetFiles(PackagesPath).Select(Path.GetFileName));
        Assert.Equal("updater of 1.1.0", await File.ReadAllTextAsync(UpdaterPath, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("1.0.9", Channel)]
    [InlineData("1.1.0", "win-arm64")]
    public async Task PrepareUpdate_ZipOfAnotherVersionOrSystem_IsRefused(string version, string channel)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only the Windows setup installs copies that update themselves.");
        var installation = CreateInstallation();

        await Assert.ThrowsAsync<InvalidDataException>(() => installation.PrepareUpdateAsync(CreatePortableZip(version, channel), "1.1.0", TestContext.Current.CancellationToken));

        Assert.Null(installation.PreparedVersion);
        Assert.Empty(Directory.GetFiles(PackagesPath));
    }

    private string PackagesPath => Path.Combine(_directory.FullName, "packages");

    private string UpdaterPath => Path.Combine(_directory.FullName, "Update.exe");

    private VelopackAppInstallation CreateInstallation()
    {
        Directory.CreateDirectory(PackagesPath);
        File.WriteAllText(UpdaterPath, "installed updater");
        var locator = new TestVelopackLocator(AppId, "1.0.0", PackagesPath, Path.Combine(_directory.FullName, "current"), _directory.FullName, UpdaterPath, Channel);
        return new VelopackAppInstallation(locator, NullLogger<VelopackAppInstallation>.Instance);
    }

    private string CreatePortableZip(string version, string channel)
    {
        var path = Path.Combine(_directory.FullName, "Portable.zip");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        Add("current/sq.version", $"""
            <?xml version="1.0" encoding="utf-8"?>
            <package xmlns="http://schemas.microsoft.com/packaging/2010/07/nuspec.xsd">
              <metadata><id>{AppId}</id><title>{AppId}</title><description>{AppId}</description><authors>{AppId}</authors><version>{version}</version><channel>{channel}</channel><mainExe>Listomato.Desktop.exe</mainExe></metadata>
            </package>
            """);
        Add("current/Listomato.Desktop.exe", $"app {version}");
        Add("Update.exe", $"updater of {version}");
        return path;

        void Add(string name, string content)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open());
            writer.Write(content);
        }
    }
}
