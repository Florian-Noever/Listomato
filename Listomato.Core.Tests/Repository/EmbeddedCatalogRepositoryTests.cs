using Listomato.Core.Data.Catalog;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.LanguageServ;

namespace Listomato.Core.Tests.Repository;

public sealed class EmbeddedCatalogRepositoryTests
{
    private static readonly EmbeddedCatalogRepository _catalog = new();

    public static TheoryData<string> LanguageCodes => [.. _catalog.LanguageCodes];

    [Fact]
    public void LanguageCodes_OfTheShippedCatalogue_AreGermanAndEnglish() => Assert.Equal(["de", "en"], _catalog.LanguageCodes.Order());

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void LoadLanguage_EveryLanguage_HasAWordForEveryArticle(string code)
    {
        var fallback = _catalog.LoadLanguage(LanguageService.FallbackCode).Words.Select(word => word.Article.Id).Distinct();

        Assert.Equal(fallback, _catalog.LoadLanguage(code).Words.Select(word => word.Article.Id).Distinct());
    }

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void LoadLanguage_EveryArticle_HasOnePreferredWord(string code)
        => Assert.All(_catalog.LoadLanguage(code).Words.GroupBy(word => word.Article.Id), words => Assert.Single(words, word => word.Use == WordUse.Preferred));

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void LoadLanguage_EveryArticle_HasAValidPopularity(string code)
        => Assert.All(_catalog.LoadLanguage(code).Words, word => Assert.InRange(word.Article.Popularity, 1, 9));

    [Fact]
    public void LoadLanguage_UnknownLanguage_Throws() => Assert.Throws<ArgumentException>(() => _catalog.LoadLanguage("xx"));
}
