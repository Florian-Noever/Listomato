namespace Listomato.Core.Data.History;

/// <summary>The document that holds what was bought when. It never leaves the device.</summary>
public sealed record PurchaseHistory : IStoredDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public IReadOnlyList<ShoppingTrip> Trips { get; init; } = [];

    /// <summary>The days on which a list was shared.</summary>
    public IReadOnlyList<DateOnly> SharingDays { get; init; } = [];
}
