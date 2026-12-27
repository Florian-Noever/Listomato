using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Data.Vocabulary;

/// <summary>What the app has learned about something the user puts on lists.</summary>
public sealed record PersonalWord
{
    /// <summary>The entry as the user last wrote it.</summary>
    public required string Name { get; init; }

    /// <summary>The symbol the user chose; null for the one of the recognized article.</summary>
    public string? Icon { get; init; }

    /// <summary>The department the user chose; null for the one of the recognized article.</summary>
    public Department? Department { get; init; }

    /// <summary>How often it was ticked off.</summary>
    public int Purchases { get; init; }

    public DateTimeOffset? LastPurchase { get; init; }
}
