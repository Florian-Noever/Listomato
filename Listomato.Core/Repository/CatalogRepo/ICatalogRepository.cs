using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Repository.CatalogRepo;

/// <summary>Reads the catalogue the app ships.</summary>
public interface ICatalogRepository
{
    /// <summary>The two-letter codes of the languages the catalogue has words for.</summary>
    IReadOnlyList<string> LanguageCodes { get; }

    LanguagePack LoadLanguage(string code);
}
