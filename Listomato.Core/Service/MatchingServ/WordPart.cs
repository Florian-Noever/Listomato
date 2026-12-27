using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>A folded text that completes to a word of the catalogue: the word itself, a later part such as "frites" of "Pommes frites", or a misspelling.</summary>
/// <param name="Text">The folded text.</param>
/// <param name="Word">The word it completes to.</param>
/// <param name="IsWhole">Whether the text stands for the whole word.</param>
/// <param name="Mistakes">How many mistakes the text has, which counts a misspelling as one.</param>
internal sealed record WordPart(string Text, CatalogWord Word, bool IsWhole, int Mistakes = 0);
