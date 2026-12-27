namespace Listomato.Core.Data.Catalog;

/// <summary>A unit of amounts, such as "Dose".</summary>
public sealed record AmountUnit
{
    /// <summary>What the unit is called in every language, such as "can".</summary>
    public required string Id { get; init; }

    /// <summary>The unit after the number one.</summary>
    public required string One { get; init; }

    /// <summary>The unit after other numbers; null when it stays the same.</summary>
    public string? Many { get; init; }

    /// <summary>Other ways to write it, such as "pck".</summary>
    public IReadOnlyList<string> Also { get; init; } = [];
}
