using System.Security.Cryptography;

using Listomato.Core.Service.SettingsServ;
using Listomato.Data;
using Listomato.Desktop.Service.UpdateServ;
using Listomato.Service.UpdateServ;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Listomato.Tests.Desktop;

/// <summary>A newer release downloaded into a copy installed with the Windows setup, and installed as the app closes.</summary>
public sealed class AppUpdaterTests : IDisposable
{
    private static readonly ReleaseAsset _portableZip = new()
    {
        Name = FakeAppInstallation.AssetName,
        DownloadUrl = new Uri($"https://github.com/Florian-Noever/Listomato/releases/download/v1.1.0/{FakeAppInstallation.AssetName}"),
        Size = 3,
        Sha256 = Convert.ToHexStringLower(SHA256.HashData([1, 2, 3])),
    };

    private static readonly AppRelease _release = new()
    {
        Version = "1.1.0",
        PageUrl = new Uri("https://github.com/Florian-Noever/Listomato/releases/tag/v1.1.0"),
        Assets = [_portableZip with { Name = "Listomato.apk" }, _portableZip],
    };

    private readonly FakeUpdateService _updates = new();
    private readonly FakeAppInstallation _installation = new();
    private readonly RecordingLifetimeService _lifetime = new();
    private readonly ServiceProvider _services = TestServices.Create();

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task Prepare_ReleaseWithTheFileThisCopyUpdatesFrom_DownloadsAndReadiesIt()
    {
        var updater = Create();

        Assert.True(await updater.PrepareAsync(_release, TestContext.Current.CancellationToken));

        Assert.Equal([_portableZip], _updates.Downloads);
        Assert.Equal(("1.1.0", true), Assert.Single(_installation.Prepared));
        Assert.Equal("1.1.0", updater.ReadyVersion);
        Assert.False(File.Exists(_installation.UpdateDownloadPath), "The download was left behind.");
    }

    [Theory]
    [InlineData(FakeAppInstallation.AssetName, false)]
    [InlineData("Listomato-osx-arm64-Portable.zip", true)]
    public async Task Prepare_ReleaseWithoutTheFileThisCopyUpdatesFromWithAChecksum_DownloadsNothing(string name, bool hasChecksum)
    {
        var updater = Create();
        var release = _release with { Assets = [_portableZip with { Name = name, Sha256 = hasChecksum ? _portableZip.Sha256 : null }] };

        Assert.False(await updater.PrepareAsync(release, TestContext.Current.CancellationToken));

        Assert.Empty(_updates.Downloads);
        Assert.Null(updater.ReadyVersion);
    }

    [Fact]
    public async Task Prepare_CopyThatCannotInstallUpdates_DownloadsNothing()
    {
        var updater = Create(installation: new FakeAppInstallation { CanInstallUpdates = false });

        Assert.False(updater.CanInstallUpdates);
        Assert.False(await updater.PrepareAsync(_release, TestContext.Current.CancellationToken));
        Assert.Empty(_updates.Downloads);
    }

    [Fact]
    public async Task Prepare_DownloadFails_IsAnUpdateExceptionAndReadiesNothing()
    {
        var updater = Create(updates: new FakeUpdateService { DownloadFailure = "Connection reset." });

        var exception = await Assert.ThrowsAsync<UpdateException>(() => updater.PrepareAsync(_release, TestContext.Current.CancellationToken));

        Assert.Equal("Connection reset.", exception.Message);
        Assert.Empty(_installation.Prepared);
        Assert.Null(updater.ReadyVersion);
    }

    [Fact]
    public async Task Prepare_DownloadHoldsNoUpdateOfThisApp_IsAnUpdateExceptionAndDeletesTheDownload()
    {
        var installation = new FakeAppInstallation { PreparationFailure = "The package is for another app." };
        var updater = Create(installation: installation);

        var exception = await Assert.ThrowsAsync<UpdateException>(() => updater.PrepareAsync(_release, TestContext.Current.CancellationToken));

        Assert.Equal("The package is for another app.", exception.Message);
        Assert.Null(updater.ReadyVersion);
        Assert.False(File.Exists(installation.UpdateDownloadPath), "The download was left behind.");
    }

    [Fact]
    public async Task Prepare_ReleaseAlreadyReady_DownloadsItOnlyOnce()
    {
        var updater = Create();
        await updater.PrepareAsync(_release, TestContext.Current.CancellationToken);

        Assert.True(await updater.PrepareAsync(_release, TestContext.Current.CancellationToken));

        Assert.Single(_updates.Downloads);
    }

    [Fact]
    public async Task InstallIfReady_UpdateReady_InstallsItOnceWithoutARestart()
    {
        var updater = await CreateWithReadyUpdateAsync();

        updater.InstallIfReady();
        updater.InstallIfReady();

        Assert.Equal([false], _installation.Installs);
        Assert.Equal(0, _lifetime.Shutdowns);
    }

    [Fact]
    public void InstallIfReady_NothingReady_InstallsNothing()
    {
        var updater = Create();

        updater.InstallIfReady();

        Assert.Empty(_installation.Installs);
    }

    [Fact]
    public async Task InstallIfReady_AutomaticInstallsTurnedOff_InstallsNothing()
    {
        var updater = await CreateWithReadyUpdateAsync();
        Settings.Update(settings => settings with { InstallsUpdates = false });

        updater.InstallIfReady();

        Assert.Empty(_installation.Installs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RestartToInstall_UpdateReady_ClosesTheAppAndInstallsWithARestart(bool installAutomatically)
    {
        var updater = await CreateWithReadyUpdateAsync();
        Settings.Update(settings => settings with { InstallsUpdates = installAutomatically });

        updater.RestartToInstall();
        updater.InstallIfReady();

        Assert.Equal(1, _lifetime.Shutdowns);
        Assert.Equal([true], _installation.Installs);
    }

    private ISettingsService Settings => _services.GetRequiredService<ISettingsService>();

    private AppUpdater Create(FakeUpdateService? updates = null, FakeAppInstallation? installation = null)
        => new(updates ?? _updates, installation ?? _installation, _lifetime, Settings, NullLogger<AppUpdater>.Instance);

    private async Task<AppUpdater> CreateWithReadyUpdateAsync()
    {
        var updater = Create();
        await updater.PrepareAsync(_release, TestContext.Current.CancellationToken);
        return updater;
    }
}
