namespace Listomato.Core.Data.Catalog;

/// <summary>What the word recognition has to know about a language besides its words.</summary>
public sealed record LanguageRules
{
    /// <summary>The Snowball algorithm that reduces a word to its stem, such as "german".</summary>
    public required string Stemmer { get; init; }

    public required HeadPosition HeadPosition { get; init; }

    /// <summary>The endings a word may take on in front of another one, such as the "n" of "Tomatensaft"; the empty one stands for none.</summary>
    public required IReadOnlyList<string> CompoundLinks { get; init; }

    /// <summary>Words short enough to end others by chance that still count as the end of a compound, such as "Eis" in "Erdbeereis".</summary>
    public required IReadOnlyList<string> ShortHeads { get; init; }

    /// <summary>Whether nouns start with a capital letter in the middle of an entry, too.</summary>
    public bool CapitalizesNouns { get; init; }

    /// <summary>Other ways to write a letter, by what they stand for once accents are dropped, such as "ae" for the "a" of "Käse".</summary>
    public required IReadOnlyDictionary<string, string> Spellings { get; init; }
}
