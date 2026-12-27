using Listomato.Core.Data.Lists;
using Listomato.Core.Repository.AppDataRepo;

namespace Listomato.Core.Repository.ShoppingListRepo;

public interface IShoppingListRepository
{
    /// <summary>Loads the stored lists; nothing when none are stored.</summary>
    /// <exception cref="UnreadableDataException">The stored lists cannot be read, or a newer version wrote them.</exception>
    Task<IReadOnlyList<ShoppingList>> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(IReadOnlyList<ShoppingList> lists, CancellationToken cancellationToken = default);
}
