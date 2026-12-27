namespace Listomato.Core.Data.Catalog;

/// <summary>How a language writes amounts.</summary>
public sealed record AmountRules
{
    public required string DecimalSeparator { get; init; }
    public required IReadOnlyList<AmountUnit> Units { get; init; }

    /// <summary>Numbers that are written as words.</summary>
    public required IReadOnlyDictionary<string, decimal> Numbers { get; init; }

    /// <summary>Words between an amount and what it is of, such as "of" in "a can of tomatoes"; none when the language has no such word.</summary>
    public required IReadOnlyList<string> Connectors { get; init; }

    /// <summary>Amounts without a number, such as "a few".</summary>
    public required IReadOnlyList<string> Inexact { get; init; }
}
