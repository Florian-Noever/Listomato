namespace Listomato.Service.UpdateServ;

/// <summary>Keeps an installed app up to date. The web version and app stores do this by themselves.</summary>
public interface IUpdateService
{
    /// <summary>Whether this copy can update itself.</summary>
    bool IsSupported { get; }

    /// <summary>Downloads a newer version, if there is one, and installs it once the app is closed.</summary>
    /// <returns>The newer version; null when this is the newest.</returns>
    /// <exception cref="UpdateException">The releases cannot be reached, or the download failed.</exception>
    Task<string?> PrepareAsync(CancellationToken cancellationToken = default);

    /// <summary>Installs the prepared version right away and starts the app again.</summary>
    void Restart();
}
