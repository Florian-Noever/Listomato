using Listomato.Core.Data.Lists;

namespace Listomato.Core.Service.ShoppingListServ;

/// <summary>Holds the shopping list and stores every change right away.</summary>
public interface IShoppingListService
{
    ShoppingList Current { get; }

    /// <summary>Raised after <see cref="Current"/> was replaced by a changed list.</summary>
    event Action? Changed;

    /// <summary>Loads the stored list; an empty one stays in effect when the storage cannot be read.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an entry, spelled as in the catalogue when it holds the word. What is on the list already is not added twice;
    /// when it was done, it is to be bought again.
    /// </summary>
    AddResult Add(string text);

    /// <summary>Whether an entry like this one is still to be bought.</summary>
    bool IsOpen(string text);

    void SetChecked(Guid itemId, bool isChecked);

    void Rename(Guid itemId, string name);

    /// <summary>Takes an item off the list. The result lets <see cref="Restore"/> put it back.</summary>
    IReadOnlyList<RemovedItem> Remove(Guid itemId);

    /// <summary>Takes everything off the list that is done. The result lets <see cref="Restore"/> put it back.</summary>
    IReadOnlyList<RemovedItem> RemoveChecked();

    void Restore(IReadOnlyList<RemovedItem> removed);

    /// <summary>Completes once every change made so far is stored.</summary>
    Task FlushAsync();
}
