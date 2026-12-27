using Listomato.Core.Data.Lists;

namespace Listomato.Core.Service.ShoppingListServ;

/// <summary>
/// Holds the shopping list and stores every change right away. Nothing is saved before a successful <see cref="LoadAsync"/>,
/// and stored lists that cannot be read are copied aside before an empty one replaces them.
/// </summary>
public interface IShoppingListService
{
    ShoppingList Current { get; }

    /// <summary>Raised after <see cref="Current"/> was replaced by a changed list.</summary>
    event Action? Changed;

    /// <summary>Loads the stored list; an empty one stays in effect when the storage cannot be read.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds an entry, spelled as in the catalogue when it holds the word.</summary>
    ShoppingItem Add(string text);

    void SetChecked(Guid itemId, bool isChecked);

    /// <summary>Completes once every change made so far is stored.</summary>
    Task FlushAsync();
}
