namespace Listomato.Core.Data.Lists;

/// <summary>How much of an item to buy.</summary>
/// <param name="Value">The number; null when the amount is only described, such as "a few".</param>
/// <param name="Unit">The id of the unit, such as "can", or the description; null for a mere count.</param>
/// <param name="Size">What each one holds, such as the 500 g of "2 × 500 g"; null when the user did not say.</param>
public sealed record Amount(decimal? Value, string? Unit, Amount? Size = null);
