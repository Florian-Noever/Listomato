namespace Listomato.Core.Data.Lists;

/// <summary>One entry of a shopping list. The id and the time of the last change let two devices merge their lists.</summary>
public sealed record ShoppingItem
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }

    /// <summary>How much to buy; null when the user did not say.</summary>
    public Amount? Amount { get; init; }

    public bool IsChecked { get; init; }
    public required DateTimeOffset ChangedAt { get; init; }
}
