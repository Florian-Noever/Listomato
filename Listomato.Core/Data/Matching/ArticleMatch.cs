using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Data.Matching;

/// <summary>The word of the catalogue an entry was recognized by.</summary>
public sealed record ArticleMatch(CatalogWord Word, MatchKind Kind);
