using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Settings;
using Listomato.Core.Service.SettingsServ;
using Listomato.Data;
using Listomato.Service.BrowserServ;
using Listomato.Service.NotificationServ;
using Listomato.Service.UpdateServ;

using Microsoft.Extensions.Logging;

namespace Listomato.ViewModels;

/// <summary>
/// Looks for a newer release at start or when asked. A copy installed with the Windows setup downloads it and installs it when the app
/// closes, or at once with a restart; any other copy points it out and opens its page.
/// </summary>
public sealed partial class UpdateViewModel : ObservableObject
{
    public AppTexts Texts { get; }

    /// <summary>Whether this copy downloads and installs newer releases by itself.</summary>
    public bool CanInstall => _updater.CanInstallUpdates;

    /// <summary>Whether a newer release is downloaded and waits to be installed.</summary>
    public bool IsReady => _updater.ReadyVersion is not null;

    /// <summary>Whether there is a newer release that this copy has not downloaded.</summary>
    public bool IsOnlyFound => NewerRelease is not null && !IsReady;

    /// <summary>Whether there is nothing better to do than to look for a newer release.</summary>
    public bool IsUnknown => NewerRelease is null && !IsReady;

    /// <summary>What the last check has found.</summary>
    [ObservableProperty]
    public partial string? Status { get; private set; }

    public bool ChecksAtStart
    {
        get => _settings.Current.ChecksForUpdates;
        set => Update(settings => settings with { ChecksForUpdates = value });
    }

    public bool InstallsAutomatically
    {
        get => _settings.Current.InstallsUpdates;
        set
        {
            Update(settings => settings with { InstallsUpdates = value });
            if (IsReady)
                Status = DescribeReady();
        }
    }

    private readonly IUpdateService _updates;
    private readonly IAppUpdater _updater;
    private readonly ISettingsService _settings;
    private readonly IBrowserService _browser;
    private readonly INotificationService _notifications;
    private readonly ILogger<UpdateViewModel> _logger;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOnlyFound), nameof(IsUnknown))]
    private partial AppRelease? NewerRelease { get; set; }

    public UpdateViewModel(IUpdateService updates, IAppUpdater updater, ISettingsService settings, IBrowserService browser, INotificationService notifications, ILogger<UpdateViewModel> logger, AppTexts texts)
    {
        _updates = updates;
        _updater = updater;
        _settings = settings;
        _browser = browser;
        _notifications = notifications;
        _logger = logger;
        Texts = texts;
        Status = IsReady ? DescribeReady() : null;
    }

    /// <summary>Looks for a newer release when the settings ask for that at start, and tells about it. A check that fails only shows in the settings.</summary>
    public async Task CheckAtStartAsync()
    {
        if (!ChecksAtStart)
            return;

        await CheckCommand.ExecuteAsync(null);
        if (IsReady)
            _notifications.Show(AppTexts.Fill(Texts.UpdateReady, _updater.ReadyVersion), Texts.Restart, Restart);
        else if (NewerRelease is { } release)
            _notifications.Show(AppTexts.Fill(Texts.UpdateAvailable, release.Version), Texts.OpenRelease, () => OpenReleaseCommand.Execute(null));
    }

    [RelayCommand]
    private async Task CheckAsync()
    {
        try
        {
            Status = Texts.CheckingForUpdates;
            NewerRelease = await _updates.FindNewerReleaseAsync();
            Status = NewerRelease is { } release ? AppTexts.Fill(Texts.UpdateAvailable, release.Version) : Texts.NewestVersion;
            await PrepareAsync();
        }
        catch (UpdateException ex)
        {
            _logger.LogWarning(ex, "The check for a newer version failed");
            Status = Texts.UpdateCheckFailed;
        }
    }

    [RelayCommand]
    private Task OpenReleaseAsync() => NewerRelease is { } release ? _browser.OpenAsync(release.PageUrl) : Task.CompletedTask;

    [RelayCommand]
    private void Restart() => _updater.RestartToInstall();

    /// <summary>Downloads the found release where this copy can install it and the settings ask for that. When the download fails, the release is only pointed out.</summary>
    private async Task PrepareAsync()
    {
        if (NewerRelease is not { } release || !CanInstall || !InstallsAutomatically)
            return;

        var status = Status;
        try
        {
            Status = AppTexts.Fill(Texts.DownloadingUpdate, release.Version);
            Status = await _updater.PrepareAsync(release) ? DescribeReady() : status;
        }
        catch (UpdateException ex)
        {
            _logger.LogWarning(ex, "Version {Version} could not be downloaded", release.Version);
            Status = AppTexts.Fill(Texts.UpdateDownloadFailed, release.Version);
        }

        OnPropertyChanged(nameof(IsReady));
        OnPropertyChanged(nameof(IsOnlyFound));
    }

    private string DescribeReady() => AppTexts.Fill(InstallsAutomatically ? Texts.UpdateInstallsOnClose : Texts.UpdateReady, _updater.ReadyVersion);

    private void Update(Func<AppSettings, AppSettings> change) => _settings.Update(change);
}
