using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>A folded text that completes to a word of the catalogue: the word itself, a later part such as "frites" of "Pommes frites", or a misspelling.</summary>
internal sealed record WordPart(string Text, CatalogWord Word, bool IsWhole);
