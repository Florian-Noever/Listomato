namespace Listomato.Core.Data.Catalog;

/// <summary>What the word recognition has to know about a language besides its words. Endings, links and the like are written without accents.</summary>
public sealed record LanguageRules
{
    /// <summary>Which of several words names the article.</summary>
    public required HeadPosition HeadPosition { get; init; }

    /// <summary>Where the last word names the article: words behind which it is only described, such as the "with" of "bread with seeds".</summary>
    public IReadOnlyList<string> Prepositions { get; init; } = [];

    /// <summary>Which part names the article where words are written together: the last one of "Tomatensaft"; null when the language keeps them apart.</summary>
    public HeadPosition? CompoundHead { get; init; }

    /// <summary>The endings a word may take on in front of another one, such as the "n" of "Tomatensaft"; the empty one stands for none.</summary>
    public IReadOnlyList<string> CompoundLinks { get; init; } = [""];

    /// <summary>Words so short that they turn up in others by chance, but still name the article in a compound or phrase, such as "Eis" in "Erdbeereis".</summary>
    public IReadOnlyList<string> ShortHeads { get; init; } = [];

    /// <summary>
    /// What the forms of a word end with, by what stands in its place when the forms are compared: the "ies" of "berries" for the "y" of "berry",
    /// and nothing for the "n" of "Tomaten". What stands for itself is no ending, such as the "is" of "Eis" although others end with "s".
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Endings { get; init; } = new Dictionary<string, string[]>();

    /// <summary>What can be in front of a word without changing it, such as the Arabic article.</summary>
    public IReadOnlyList<string> Prefixes { get; init; } = [];

    /// <summary>How many letters have to be left when a prefix or an ending is taken off.</summary>
    public int ShortestStem { get; init; } = 3;

    /// <summary>Whether nouns start with a capital letter in the middle of an entry, too.</summary>
    public bool CapitalizesNouns { get; init; }

    /// <summary>Whether spaces separate words, unlike in Chinese.</summary>
    public bool SeparatesWords { get; init; } = true;

    /// <summary>Whether a space separates syllables instead of words, as in Vietnamese, where a syllable of a known word often means something else by itself.</summary>
    public bool SeparatesSyllables { get; init; }

    /// <summary>Whether accents make other words, as in Vietnamese. They can still be left out, but not be wrong.</summary>
    public bool DistinguishesAccents { get; init; }

    /// <summary>Other ways to write a letter, by what they stand for once accents are dropped, such as "ae" for the "a" of "Käse".</summary>
    public IReadOnlyDictionary<string, string> Spellings { get; init; } = new Dictionary<string, string>();

    /// <summary>Capital letters whose small ones differ from other languages, such as the Turkish "I".</summary>
    public IReadOnlyDictionary<char, char> SmallLetters { get; init; } = new Dictionary<char, char>();
}
