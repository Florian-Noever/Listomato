using Listomato.Service.UpdateServ;

using Velopack;
using Velopack.Sources;

namespace Listomato.Desktop;

/// <summary>Updates copies that were installed with the setup, or that run as an AppImage, from the releases on GitHub.</summary>
internal sealed class VelopackUpdateService : IUpdateService
{
    private const string RepositoryUrl = "https://github.com/Florian-Noever/Listomato";

    private readonly UpdateManager _manager = new(new GithubSource(RepositoryUrl, accessToken: null, prerelease: false));
    private VelopackAsset? _prepared;

    public bool IsSupported => _manager.IsInstalled;

    public async Task<string?> PrepareAsync(CancellationToken cancellationToken = default)
    {
        if (await _manager.CheckForUpdatesAsync() is not { } update)
            return null;

        await _manager.DownloadUpdatesAsync(update, cancelToken: cancellationToken);
        _prepared = update.TargetFullRelease;
        _manager.WaitExitThenApplyUpdates(_prepared, silent: true, restart: false);
        return _prepared.Version.ToString();
    }

    public void Restart()
    {
        if (_prepared is null)
            throw new InvalidOperationException("No newer version is prepared.");

        _manager.ApplyUpdatesAndRestart(_prepared);
    }
}
