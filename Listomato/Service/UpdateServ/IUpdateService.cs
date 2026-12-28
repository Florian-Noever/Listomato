using Listomato.Data;

namespace Listomato.Service.UpdateServ;

/// <summary>
/// Finds out whether a release newer than the running version is out, and downloads its files. Only released desktop apps have this
/// service: Google Play updates the Android app, and the browser always gets the newest web version.
/// </summary>
public interface IUpdateService
{
    /// <summary>Looks for a release newer than the running version.</summary>
    /// <returns>The newest release; null when the running version is the newest.</returns>
    /// <exception cref="UpdateException">The releases cannot be reached or read.</exception>
    Task<AppRelease?> FindNewerReleaseAsync(CancellationToken cancellationToken = default);

    /// <summary>Downloads a file of a release and checks that it arrived whole and unchanged.</summary>
    /// <exception cref="UpdateException">The file cannot be downloaded, or it does not match the size or checksum of the release.</exception>
    Task DownloadAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default);
}
