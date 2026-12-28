using Listomato.Data;
using Listomato.Service.UpdateServ;

namespace Listomato.Tests;

/// <summary>Finds a newer release and downloads its files, or fails as an unreachable release list would, and counts the checks.</summary>
internal sealed class FakeUpdateService : IUpdateService
{
    /// <summary>The release the next check finds, or <see langword="null"/> for none.</summary>
    public AppRelease? Newer { get; init; }

    /// <summary>Why the next check fails, or <see langword="null"/> when it succeeds.</summary>
    public string? Failure { get; init; }

    /// <summary>What the next check waits for.</summary>
    public Task Connection { get; init; } = Task.CompletedTask;

    public int Checks { get; private set; }

    /// <summary>Why the next download fails, or <see langword="null"/> when it succeeds.</summary>
    public string? DownloadFailure { get; init; }

    public List<ReleaseAsset> Downloads { get; } = [];

    public async Task<AppRelease?> FindNewerReleaseAsync(CancellationToken cancellationToken = default)
    {
        Checks++;
        await Connection;
        return Failure is null ? Newer : throw new UpdateException(Failure, new HttpRequestException(Failure));
    }

    public async Task DownloadAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default)
    {
        Downloads.Add(asset);
        if (DownloadFailure is { } failure)
            throw new UpdateException(failure, new HttpRequestException(failure));

        await File.WriteAllBytesAsync(destinationPath, [1, 2, 3], cancellationToken);
    }
}
