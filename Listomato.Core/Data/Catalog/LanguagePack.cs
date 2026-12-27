namespace Listomato.Core.Data.Catalog;

/// <summary>The words and rules of one language.</summary>
/// <param name="Code">The two-letter code of the language, such as "de".</param>
/// <param name="Rules">What the word recognition has to know about the language.</param>
/// <param name="Words">Every word the catalogue has in the language.</param>
/// <param name="Misspellings">Common ways to write some of the words wrong, with what they stand for, such as "Majonäse" for "Mayonnaise".</param>
public sealed record LanguagePack(string Code, LanguageRules Rules, IReadOnlyList<CatalogWord> Words, IReadOnlyDictionary<string, string> Misspellings);
