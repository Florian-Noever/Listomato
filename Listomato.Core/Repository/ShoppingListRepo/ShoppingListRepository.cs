using System.Text.Json;

using Listomato.Core.Data.Lists;
using Listomato.Core.Repository.AppDataRepo;

namespace Listomato.Core.Repository.ShoppingListRepo;

public sealed class ShoppingListRepository : IShoppingListRepository
{
    public const string StorageKey = "shopping-lists.json";

    private readonly IAppDataStore _store;

    public ShoppingListRepository(IAppDataStore store)
    {
        _store = store;
    }

    public async Task<IReadOnlyList<ShoppingList>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var content = await _store.ReadAsync(StorageKey, cancellationToken).ConfigureAwait(false);
        return content is null ? [] : Deserialize(content);
    }

    public Task SaveAsync(IReadOnlyList<ShoppingList> lists, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lists);

        var content = JsonSerializer.SerializeToUtf8Bytes(new ShoppingListFile { Lists = lists }, ShoppingListJsonContext.Default.ShoppingListFile);
        return _store.WriteAsync(StorageKey, content, cancellationToken);
    }

    private static IReadOnlyList<ShoppingList> Deserialize(byte[] content)
    {
        ShoppingListFile? file;
        try
        {
            file = JsonSerializer.Deserialize(content, ShoppingListJsonContext.Default.ShoppingListFile);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new UnreadableDataException(StorageKey, content, "The stored shopping lists are not lists of Listomato.", ex);
        }

        if (file?.Lists is null)
            throw new UnreadableDataException(StorageKey, content, "The stored shopping lists are empty.");
        if (file.SchemaVersion > ShoppingListFile.CurrentSchemaVersion)
            throw new UnreadableDataException(StorageKey, content, "The stored shopping lists were written by a newer version of Listomato.");
        return file.Lists;
    }
}
