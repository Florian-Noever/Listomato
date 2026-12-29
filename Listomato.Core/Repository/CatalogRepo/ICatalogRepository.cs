using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Review;

namespace Listomato.Core.Repository.CatalogRepo;

/// <summary>Reads the catalogue the app ships.</summary>
public interface ICatalogRepository
{
    /// <summary>All articles, those of a department together.</summary>
    IReadOnlyList<CatalogArticle> Articles { get; }

    /// <summary>The languages the catalogue has words for.</summary>
    IReadOnlyList<LanguageInfo> Languages { get; }

    /// <summary>Loads the words and rules of a language by its code, such as "de" or "pt-BR".</summary>
    LanguagePack LoadLanguage(string code);

    ShareCode LoadShareCode();

    /// <summary>Loads what can be reached in a year of shopping, in the order the app shows it.</summary>
    IReadOnlyList<Achievement> LoadAchievements();
}
