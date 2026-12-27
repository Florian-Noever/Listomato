namespace Listomato.Core.Data.Lists;

/// <summary>What became of an added entry.</summary>
/// <param name="Item">The item that stands for the entry, whether it is a new one or was there before.</param>
/// <param name="Outcome">What happened to it.</param>
/// <param name="Before">The item as it was before; null when it is new.</param>
public sealed record AddResult(ShoppingItem Item, AddOutcome Outcome, ShoppingItem? Before);
