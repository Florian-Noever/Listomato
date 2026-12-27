namespace Listomato.Core.Data.Lists;

/// <summary>How much of an item to buy.</summary>
/// <param name="Value">The number; null when the amount is only described, such as "a few".</param>
/// <param name="Unit">The unit, such as "kg" or "Packung"; null for a mere count.</param>
public sealed record Amount(decimal? Value, string? Unit);
