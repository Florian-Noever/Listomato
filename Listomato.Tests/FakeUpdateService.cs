using Listomato.Service.UpdateServ;

namespace Listomato.Tests;

/// <summary>An installed copy for which a newer version is out.</summary>
internal sealed class FakeUpdateService(string newerVersion) : IUpdateService
{
    public bool IsRestarted { get; private set; }

    public bool IsSupported => true;

    public Task<string?> PrepareAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>(newerVersion);

    public void Restart() => IsRestarted = true;
}
