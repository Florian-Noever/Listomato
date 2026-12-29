namespace Listomato.Core.Data.Catalog;

/// <summary>Something to buy, independent of any language.</summary>
/// <param name="Id">The name of the article in the catalogue, such as "oat-milk".</param>
/// <param name="Department">Where a supermarket keeps the article.</param>
/// <param name="Icon">The name of the symbol that shows the article.</param>
/// <param name="Popularity">How often the article is bought where the language is spoken, from 1 to 9; popular ones are suggested first.</param>
public sealed record CatalogArticle(string Id, Department Department, string Icon, int Popularity);
