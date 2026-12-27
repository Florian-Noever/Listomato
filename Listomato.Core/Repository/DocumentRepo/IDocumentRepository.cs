using Listomato.Core.Data;
using Listomato.Core.Repository.AppDataRepo;

namespace Listomato.Core.Repository.DocumentRepo;

/// <summary>Loads and saves one of the documents the app stores for the user.</summary>
public interface IDocumentRepository<T> where T : class, IStoredDocument
{
    /// <summary>Loads the document; null when none is stored.</summary>
    /// <exception cref="UnreadableDataException">The stored document cannot be read, or a newer version wrote it.</exception>
    Task<T?> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(T document, CancellationToken cancellationToken = default);
}
