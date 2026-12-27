using Listomato.Core.Repository.AppDataRepo;

namespace Listomato.Core.Tests;

/// <summary>Keeps documents in memory, and can refuse to read or write as a full or locked disk does.</summary>
internal sealed class MemoryAppDataStore : IAppDataStore
{
    public Dictionary<string, byte[]> Documents { get; } = [];
    public bool IsFailing { get; set; }

    public Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken = default)
        => IsFailing ? Task.FromException<byte[]?>(CreateFailure()) : Task.FromResult(Documents.GetValueOrDefault(key));

    public Task WriteAsync(string key, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
    {
        if (IsFailing)
            return Task.FromException(CreateFailure());

        Documents[key] = content.ToArray();
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        Documents.Remove(key);
        return Task.CompletedTask;
    }

    private static IOException CreateFailure() => new("The storage is not available.");
}
