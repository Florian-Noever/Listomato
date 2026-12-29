using Listomato.Core.Data.Catalog;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.LanguageServ;

namespace Listomato.Core.Tests.Repository;

public sealed class EmbeddedCatalogRepositoryTests
{
    private static readonly EmbeddedCatalogRepository _catalog = new();

    public static TheoryData<string> LanguageCodes => TestLanguage.Codes;

    [Fact]
    public void Languages_OfTheShippedCatalogue_HaveCodesAndNamesOfTheirOwn()
    {
        Assert.Distinct(_catalog.Languages.SelectMany(language => language.Also.Append(language.Code)));
        Assert.Distinct(_catalog.Languages.Select(language => language.Name));
    }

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

    [Theory]
    [InlineData("de", "Reblochon", "cheese")]
    [InlineData("de", "Sanddorn", "berries")]
    [InlineData("en", "Celeriac", "celeriac")]
    [InlineData("en", "Gochugaru", "chili-flakes")]
    public void LoadLanguage_WordsOfOpenFoodFacts_ComeWithTheOwnOnes(string code, string text, string articleId)
        => Assert.Contains(_catalog.LoadLanguage(code).Words, word => word.Text == text && word.Article.Id == articleId);

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void LoadLanguage_NoWord_IsThereTwice(string code)
        => Assert.All(_catalog.LoadLanguage(code).Words.GroupBy(word => word.Text), words => Assert.Single(words));

    [Fact]
    public void LoadLanguage_UnknownLanguage_Throws() => Assert.Throws<ArgumentException>(() => _catalog.LoadLanguage("xx"));
}
