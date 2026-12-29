namespace Listomato.Core.Data.Catalog;

/// <summary>The words and rules of one language.</summary>
public sealed record LanguagePack
{
    /// <summary>The code of the language, such as "de" or "pt-BR".</summary>
    public required string Code { get; init; }

    /// <summary>What the word recognition has to know about the language.</summary>
    public required LanguageRules Rules { get; init; }

    /// <summary>Every word the catalogue has in the language.</summary>
    public required IReadOnlyList<CatalogWord> Words { get; init; }

    /// <summary>How some of the words are typed or pronounced in other letters, such as "ぎゅうにゅう" for "牛乳" and "tamatar" for "टमाटर".</summary>
    public IReadOnlyDictionary<string, string[]> Readings { get; init; } = new Dictionary<string, string[]>();

    /// <summary>Common ways to write some of the words wrong, with what they stand for, such as "Majonäse" for "Mayonnaise".</summary>
    public required IReadOnlyDictionary<string, string> Misspellings { get; init; }

    /// <summary>Words that are no articles but look like a mistyped or another form of one, such as "Kisten" for "Kissen" and "stark" for "Stärke".</summary>
    public required IReadOnlyList<string> OtherWords { get; init; }

    /// <summary>How the language writes amounts.</summary>
    public required AmountRules Amounts { get; init; }
}
