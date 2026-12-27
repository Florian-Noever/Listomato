namespace Listomato.Core.Data.Lists;

/// <summary>The item that stands for an added entry, whether it is a new one or was there before.</summary>
public sealed record AddResult(ShoppingItem Item, AddOutcome Outcome);
