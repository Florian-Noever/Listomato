namespace Listomato.Core.Data.Lists;

/// <summary>The document the shopping lists are stored as.</summary>
public sealed record ShoppingListFile : IStoredDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>The list that is open; null stands for the first one.</summary>
    public Guid? CurrentListId { get; init; }

    public required IReadOnlyList<ShoppingList> Lists { get; init; }
}
