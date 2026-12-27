using System.Text.Json;

using Listomato.Core.Data;
using Listomato.Core.Repository.AppDataRepo;

namespace Listomato.Core.Repository.DocumentRepo;

internal sealed class JsonDocumentRepository<T> : IDocumentRepository<T> where T : class, IStoredDocument
{
    private readonly IAppDataStore _store;
    private readonly DocumentFormat<T> _format;

    public JsonDocumentRepository(IAppDataStore store, DocumentFormat<T> format)
    {
        _store = store;
        _format = format;
    }

    public async Task<T?> LoadAsync(CancellationToken cancellationToken = default)
    {
        var content = await _store.ReadAsync(_format.Key, cancellationToken).ConfigureAwait(false);
        return content is null ? null : Deserialize(content);
    }

    public Task SaveAsync(T document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        return _store.WriteAsync(_format.Key, JsonSerializer.SerializeToUtf8Bytes(document, _format.Type), cancellationToken);
    }

    private T Deserialize(byte[] content)
    {
        T? document;
        try
        {
            document = JsonSerializer.Deserialize(content, _format.Type);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new UnreadableDataException(_format.Key, content, $"The stored '{_format.Key}' is not a document of Listomato.", ex);
        }

        if (document is null)
            throw new UnreadableDataException(_format.Key, content, $"The stored '{_format.Key}' is empty.");
        if (document.SchemaVersion > _format.SchemaVersion)
            throw new UnreadableDataException(_format.Key, content, $"The stored '{_format.Key}' was written by a newer version of Listomato.");
        return document;
    }
}
