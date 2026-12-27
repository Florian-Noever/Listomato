using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Repository.CatalogRepo;

/// <summary>An article as the catalogue file describes it, where its id is the key.</summary>
internal sealed record ArticleEntry
{
    public required Department Department { get; init; }
    public required string Icon { get; init; }
    public required int Popularity { get; init; }
}
