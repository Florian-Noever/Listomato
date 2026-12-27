using Listomato.Core.Data.Lists;

namespace Listomato.Core.Service.ShoppingListServ;

/// <summary>Holds the shopping lists, of which one is open, and stores every change right away.</summary>
public interface IShoppingListService
{
    /// <summary>All lists; there is always at least one.</summary>
    IReadOnlyList<ShoppingList> Lists { get; }

    /// <summary>The open list, to which entries are added.</summary>
    ShoppingList Current { get; }

    /// <summary>Raised after a list has changed or another one was opened.</summary>
    event Action? Changed;

    /// <summary>Loads the stored lists; an empty one stays in effect when the storage cannot be read.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    void OpenList(Guid listId);

    /// <summary>Creates an empty list and opens it.</summary>
    void CreateList(string? name);

    void RenameList(Guid listId, string? name);

    /// <summary>Deletes a list, and opens a neighbour if it was open. The result lets <see cref="RestoreList"/> put it back.</summary>
    /// <exception cref="InvalidOperationException">It is the only list.</exception>
    RemovedList RemoveList(Guid listId);

    void RestoreList(RemovedList removed);

    /// <summary>
    /// Adds an entry, spelled as in the catalogue when it holds the word. What is on the list already is not added twice,
    /// but its amount grows; when it was done, it is to be bought again.
    /// </summary>
    AddResult Add(string name, Amount? amount = null);

    /// <summary>Adds several entries at once, each like <see cref="Add"/>.</summary>
    void AddAll(IEnumerable<ParsedEntry> entries);

    /// <summary>Takes back what <see cref="Add"/> did.</summary>
    void Revert(AddResult added);

    /// <summary>Whether an entry like this one is still to be bought.</summary>
    bool IsOpen(string name);

    /// <summary>Marks an item as done or open; the result tells whether it was different before.</summary>
    bool SetChecked(Guid itemId, bool isChecked);

    void Edit(Guid itemId, string name, Amount? amount);

    /// <summary>Takes an item off its list. The result lets <see cref="Restore"/> put it back.</summary>
    IReadOnlyList<RemovedItem> Remove(Guid itemId);

    /// <summary>Takes everything off the open list that is done. The result lets <see cref="Restore"/> put it back.</summary>
    IReadOnlyList<RemovedItem> RemoveChecked();

    void Restore(IReadOnlyList<RemovedItem> removed);

    /// <summary>Completes once every change made so far is stored.</summary>
    Task FlushAsync();
}
