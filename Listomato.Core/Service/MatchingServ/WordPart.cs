using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>A folded text that completes to a word of the catalogue: the word itself, a later part such as "frites" of "Pommes frites", a reading or a misspelling.</summary>
/// <param name="Text">The folded text.</param>
/// <param name="Word">The word it completes to.</param>
/// <param name="Position">How many words are in front of the part, which is 0 when the text stands for the whole word.</param>
/// <param name="Mistakes">How many mistakes the text has, which counts a misspelling as one.</param>
internal sealed record WordPart(string Text, CatalogWord Word, int Position = 0, int Mistakes = 0);
