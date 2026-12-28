using Listomato.Data;
using Listomato.Service.UpdateServ;

namespace Listomato.Tests;

/// <summary>A copy that installs newer releases by itself, or one that only finds them.</summary>
internal sealed class FakeAppUpdater : IAppUpdater
{
    public bool CanInstallUpdates { get; init; }
    public string? ReadyVersion { get; set; }

    /// <summary>Whether the download of the next release fails.</summary>
    public bool IsDownloadFailing { get; init; }

    public int Restarts { get; private set; }

    public Task<bool> PrepareAsync(AppRelease release, CancellationToken cancellationToken = default)
    {
        if (IsDownloadFailing)
            throw new UpdateException("Connection reset.", new HttpRequestException());

        ReadyVersion = release.Version;
        return Task.FromResult(true);
    }

    public void RestartToInstall() => Restarts++;

    public void InstallIfReady()
    {
    }
}
