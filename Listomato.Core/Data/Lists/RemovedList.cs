namespace Listomato.Core.Data.Lists;

/// <summary>A deleted list, with the place it had, so that it can be put back.</summary>
public sealed record RemovedList(int Index, ShoppingList List, bool WasOpen);
