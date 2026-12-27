using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Data.Matching;

/// <summary>Something that completes what was typed.</summary>
/// <param name="Name">The entry to add.</param>
/// <param name="Article">The article it stands for; null for an own word of the user.</param>
public sealed record Suggestion(string Name, CatalogArticle? Article);
