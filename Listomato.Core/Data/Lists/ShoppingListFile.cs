namespace Listomato.Core.Data.Lists;

/// <summary>The document the shopping lists are stored as.</summary>
public sealed record ShoppingListFile : IStoredDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public required IReadOnlyList<ShoppingList> Lists { get; init; }
}
