namespace Listomato.Core.Data.Catalog;

/// <summary>A unit of amounts, such as "Dose".</summary>
public sealed record AmountUnit
{
    /// <summary>The unit after the number one, which also is its name.</summary>
    public required string One { get; init; }

    /// <summary>The unit after other numbers; null when it stays the same.</summary>
    public string? Many { get; init; }

    /// <summary>Other ways to write it, such as "pck".</summary>
    public IReadOnlyList<string> Also { get; init; } = [];
}
