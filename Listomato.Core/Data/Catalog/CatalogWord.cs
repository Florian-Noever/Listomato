namespace Listomato.Core.Data.Catalog;

/// <summary>One of the words a language has for an article.</summary>
/// <param name="Text">The word as the list shows it.</param>
/// <param name="Article">What the word stands for.</param>
/// <param name="Use">How common the word is.</param>
public sealed record CatalogWord(string Text, CatalogArticle Article, WordUse Use);
