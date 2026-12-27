using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Repository.CatalogRepo;

/// <summary>Reads the catalogue the app ships.</summary>
public interface ICatalogRepository
{
    /// <summary>All articles, those of a department together.</summary>
    IReadOnlyList<CatalogArticle> Articles { get; }

    /// <summary>The two-letter codes of the languages the catalogue has words for.</summary>
    IReadOnlyList<string> LanguageCodes { get; }

    LanguagePack LoadLanguage(string code);

    ShareNumbers LoadShareNumbers();
}
