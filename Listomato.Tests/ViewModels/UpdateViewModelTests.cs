using Listomato.Core.Service.SettingsServ;
using Listomato.Data;
using Listomato.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Listomato.Tests.ViewModels;

public sealed class UpdateViewModelTests : IDisposable
{
    private static readonly AppRelease _newer = new() { Version = "1.1.0", PageUrl = new Uri("https://github.com/Florian-Noever/Listomato/releases/tag/v1.1.0") };

    private readonly ServiceProvider _services = TestServices.Create();
    private readonly RecordingNotificationService _notifications = new();
    private readonly RecordingBrowserService _browser = new();

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task CheckAtStart_CopyThatInstallsUpdates_LoadsItAndOffersARestart()
    {
        var updater = new FakeAppUpdater { CanInstallUpdates = true };
        var viewModel = Create(new FakeUpdateService { Newer = _newer }, updater);

        await viewModel.CheckAtStartAsync();
        var (message, actionText, restart) = Assert.Single(_notifications.Messages);
        restart?.Invoke();

        Assert.Equal(("Version 1.1.0 ist bereit", "Neu starten"), (message, actionText));
        Assert.Equal("Version 1.1.0 wird beim Schließen installiert.", viewModel.Status);
        Assert.Equal((true, false, false), (viewModel.IsReady, viewModel.IsOnlyFound, viewModel.IsUnknown));
        Assert.Equal(1, updater.Restarts);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task CheckAtStart_CopyThatDoesNotInstallUpdates_OpensThePageOfTheRelease(bool canInstall, bool installsAutomatically)
    {
        var updater = new FakeAppUpdater { CanInstallUpdates = canInstall };
        var viewModel = Create(new FakeUpdateService { Newer = _newer }, updater);
        viewModel.InstallsAutomatically = installsAutomatically;

        await viewModel.CheckAtStartAsync();
        var (message, actionText, open) = Assert.Single(_notifications.Messages);
        open?.Invoke();

        Assert.Equal(("Version 1.1.0 ist da", "Ansehen"), (message, actionText));
        Assert.Equal([_newer.PageUrl], _browser.Pages);
        Assert.Equal((false, true, false), (viewModel.IsReady, viewModel.IsOnlyFound, viewModel.IsUnknown));
        Assert.Null(updater.ReadyVersion);
    }

    [Fact]
    public async Task CheckAtStart_TurnedOff_LooksForNothing()
    {
        var updates = new FakeUpdateService { Newer = _newer };
        var viewModel = Create(updates);
        viewModel.ChecksAtStart = false;

        await viewModel.CheckAtStartAsync();

        Assert.Equal(0, updates.Checks);
        Assert.False(Settings.Current.ChecksForUpdates);
    }

    [Fact]
    public async Task CheckAtStart_StillRunning_AllowsNoSecondCheck()
    {
        var connection = new TaskCompletionSource();
        var viewModel = Create(new FakeUpdateService { Connection = connection.Task });

        var check = viewModel.CheckAtStartAsync();
        var canCheckMeanwhile = viewModel.CheckCommand.CanExecute(null);
        connection.SetResult();
        await check;

        Assert.False(canCheckMeanwhile);
        Assert.True(viewModel.CheckCommand.CanExecute(null));
    }

    [Fact]
    public async Task CheckAtStart_ReleasesUnreachable_OnlyShowsInTheSettings()
    {
        var viewModel = Create(new FakeUpdateService { Failure = "No such host is known." });

        await viewModel.CheckAtStartAsync();

        Assert.Empty(_notifications.Messages);
        Assert.Equal("GitHub ist gerade nicht erreichbar.", viewModel.Status);
        Assert.True(viewModel.IsUnknown);
    }

    [Fact]
    public async Task CheckAtStart_DownloadFails_PointsTheReleaseOut()
    {
        var viewModel = Create(new FakeUpdateService { Newer = _newer }, new FakeAppUpdater { CanInstallUpdates = true, IsDownloadFailing = true });

        await viewModel.CheckAtStartAsync();

        Assert.Equal("Version 1.1.0 ist da", Assert.Single(_notifications.Messages).Message);
        Assert.Equal("Version 1.1.0 konnte nicht geladen werden.", viewModel.Status);
        Assert.True(viewModel.IsOnlyFound);
    }

    [Fact]
    public async Task Check_RunningTheNewestVersion_SaysSoWithoutANotice()
    {
        var viewModel = Create(new FakeUpdateService());

        await viewModel.CheckCommand.ExecuteAsync(null);

        Assert.Equal("Das ist die neueste Version.", viewModel.Status);
        Assert.Empty(_notifications.Messages);
    }

    [Fact]
    public async Task InstallsAutomatically_TurnedOffWithAnUpdateReady_LeavesItToTheRestart()
    {
        var viewModel = Create(new FakeUpdateService { Newer = _newer }, new FakeAppUpdater { CanInstallUpdates = true });
        await viewModel.CheckCommand.ExecuteAsync(null);

        viewModel.InstallsAutomatically = false;

        Assert.False(Settings.Current.InstallsUpdates);
        Assert.Equal("Version 1.1.0 ist bereit", viewModel.Status);
        Assert.True(viewModel.IsReady);
    }

    [Fact]
    public void Create_UpdateReadyFromBefore_StillOffersIt()
    {
        var viewModel = Create(new FakeUpdateService(), new FakeAppUpdater { CanInstallUpdates = true, ReadyVersion = "1.1.0" });

        Assert.Equal("Version 1.1.0 wird beim Schließen installiert.", viewModel.Status);
        Assert.True(viewModel.IsReady);
    }

    private ISettingsService Settings => _services.GetRequiredService<ISettingsService>();

    private UpdateViewModel Create(FakeUpdateService updates, FakeAppUpdater? updater = null)
        => new(updates, updater ?? new FakeAppUpdater(), Settings, _browser, _notifications, NullLogger<UpdateViewModel>.Instance, _services.GetRequiredService<AppTexts>());
}
