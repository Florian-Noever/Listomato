namespace Listomato.Core.Data.Catalog;

/// <summary>How a language writes amounts.</summary>
public sealed record AmountRules
{
    public required string DecimalSeparator { get; init; }

    /// <summary>Which numbers go with which form of a unit.</summary>
    public PluralRule PluralRule { get; init; }

    /// <summary>Whether a space separates a number from its unit, unlike in "3個".</summary>
    public bool SeparatesUnits { get; init; } = true;

    /// <summary>Whether amounts can be written together with what they are of, as in "牛奶2瓶".</summary>
    public bool JoinsAmounts { get; init; }

    public required IReadOnlyList<AmountUnit> Units { get; init; }

    /// <summary>
    /// Words that only help to count, such as "本" in "きゅうり3本". An amount keeps the one that was typed, but no other language has a word for it.
    /// </summary>
    public IReadOnlyList<string> Counters { get; init; } = [];

    /// <summary>Numbers that are written as one or more words.</summary>
    public required IReadOnlyDictionary<string, decimal> Numbers { get; init; }

    /// <summary>Words that hold a number and a unit, by what they stand for, such as "sekilo" for "1 kg" and "علبتين" for "2 علبة".</summary>
    public IReadOnlyDictionary<string, string> Contractions { get; init; } = new Dictionary<string, string>();

    /// <summary>What is added to the number or to the unit in front of it, such as "and a half" in "a pound and a half".</summary>
    public IReadOnlyDictionary<string, decimal> Additions { get; init; } = new Dictionary<string, decimal>();

    /// <summary>
    /// Words that make the number in front of them tell what an article is like, not how much of it is wanted, such as "watt" in "60 watt bulb".
    /// Some do so with one number only, such as "half price".
    /// </summary>
    public IReadOnlyList<string> Properties { get; init; } = [];

    /// <summary>Words between an amount and what it is of, such as "of" in "a can of tomatoes"; none when the language has no such word.</summary>
    public required IReadOnlyList<string> Connectors { get; init; }

    /// <summary>Amounts without a number, such as "a few".</summary>
    public required IReadOnlyList<string> Inexact { get; init; }
}
