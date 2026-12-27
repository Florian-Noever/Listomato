using Listomato.Core.Repository.AppDataRepo;

namespace Listomato.Tests;

/// <summary>Keeps documents in memory, where a test can hand them to a second app as if it was restarted.</summary>
internal sealed class MemoryAppDataStore : IAppDataStore
{
    private readonly Dictionary<string, byte[]> _documents = [];

    public Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult(_documents.GetValueOrDefault(key));

    public Task WriteAsync(string key, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
    {
        _documents[key] = content.ToArray();
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        _documents.Remove(key);
        return Task.CompletedTask;
    }
}
