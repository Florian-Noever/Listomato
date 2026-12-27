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
    /// Adds an entry, spelled as in the catalogue when it holds the word. What is on the list already is not added twice,
    /// but its amount grows; when it was done, it is to be bought again.
    /// </summary>
    AddResult Add(string name, Amount? amount = null);

    /// <summary>Takes back what <see cref="Add"/> did.</summary>
    void Revert(AddResult added);

    /// <summary>Whether an entry like this one is still to be bought.</summary>
    bool IsOpen(string name);

    /// <summary>Marks an item as done or open; the result tells whether it was different before.</summary>
    bool SetChecked(Guid itemId, bool isChecked);

    void Edit(Guid itemId, string name, Amount? amount);

    /// <summary>Takes an item off the list. The result lets <see cref="Restore"/> put it back.</summary>
    IReadOnlyList<RemovedItem> Remove(Guid itemId);

    /// <summary>Takes everything off the list that is done. The result lets <see cref="Restore"/> put it back.</summary>
    IReadOnlyList<RemovedItem> RemoveChecked();

    void Restore(IReadOnlyList<RemovedItem> removed);

    /// <summary>Completes once every change made so far is stored.</summary>
    Task FlushAsync();
}
