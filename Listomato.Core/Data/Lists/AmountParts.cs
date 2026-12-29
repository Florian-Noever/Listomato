namespace Listomato.Core.Data.Lists;

/// <summary>An amount in two parts that can be edited on their own.</summary>
/// <param name="Text">What stands in front of the unit, such as "2" or "2 × 500".</param>
/// <param name="Unit">The id of the unit, such as "can"; null when there is none.</param>
public sealed record AmountParts(string Text, string? Unit);
