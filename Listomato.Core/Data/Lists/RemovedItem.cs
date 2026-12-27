namespace Listomato.Core.Data.Lists;

/// <summary>An item that was taken off the list, with the place it had, so that it can be put back.</summary>
public sealed record RemovedItem(int Index, ShoppingItem Item);
