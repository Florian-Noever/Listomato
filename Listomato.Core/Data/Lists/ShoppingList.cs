namespace Listomato.Core.Data.Lists;

public sealed record ShoppingList
{
    public required Guid Id { get; init; }

    /// <summary>The name the user gave the list; null shows a default name in the language of the app.</summary>
    public string? Name { get; init; }

    public IReadOnlyList<ShoppingItem> Items { get; init; } = [];
}
