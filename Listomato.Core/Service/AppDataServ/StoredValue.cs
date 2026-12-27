using Listomato.Core.Data;
using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Repository.DocumentRepo;

using Microsoft.Extensions.Logging;

namespace Listomato.Core.Service.AppDataServ;

/// <summary>
/// Holds a stored document and saves every change of it right away. Nothing is saved before a successful <see cref="LoadAsync"/>,
/// and a stored document that cannot be read is copied aside before another one replaces it.
/// </summary>
internal sealed class StoredValue<T> where T : class, IStoredDocument
{
    public T Current { get; private set; }

    private readonly IDocumentRepository<T> _repository;
    private readonly IUnreadableDataService _unreadable;
    private readonly ILogger _logger;
    private readonly SaveQueue<T> _saves;
    private bool _isLoaded;

    public StoredValue(T initial, IDocumentRepository<T> repository, IUnreadableDataService unreadable, ILogger logger)
    {
        Current = initial;
        _repository = repository;
        _unreadable = unreadable;
        _logger = logger;
        _saves = new SaveQueue<T>(document => _repository.SaveAsync(document), ex => _logger.LogError(ex, "The {Document} could not be stored", typeof(T).Name));
    }

    /// <summary>Loads the stored document; the initial one stays in effect when none is stored or the storage is not available.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Current = await ReadAsync(cancellationToken) ?? Current;
            _isLoaded = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "The {Document} could not be loaded; the app goes on without it and does not save it", typeof(T).Name);
        }
    }

    public void Replace(T document)
    {
        ArgumentNullException.ThrowIfNull(document);

        Current = document;
        if (_isLoaded)
            _saves.Enqueue(document);
    }

    /// <summary>Completes once every change made so far is stored.</summary>
    public Task FlushAsync() => _saves.WhenSavedAsync();

    private async Task<T?> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _repository.LoadAsync(cancellationToken);
        }
        catch (UnreadableDataException ex)
        {
            await _unreadable.KeepAsync(ex, cancellationToken);
            return null;
        }
    }
}
