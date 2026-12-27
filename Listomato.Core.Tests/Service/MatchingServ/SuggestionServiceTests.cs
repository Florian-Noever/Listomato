using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class SuggestionServiceTests
{
    private const int Count = 3;

    private static readonly SuggestionService _german = new(TestLanguage.CreateIndex(TestLanguage.German));
    private static readonly SuggestionService _english = new(TestLanguage.CreateIndex(TestLanguage.English));

    public static TheoryData<string, string[]> GermanStarts => TestLanguage.ReadCases(TestLanguage.German, "starts.txt");
    public static TheoryData<string, string[]> EnglishStarts => TestLanguage.ReadCases(TestLanguage.English, "starts.txt");

    [Theory]
    [MemberData(nameof(GermanStarts))]
    public void Suggest_GermanStart_OffersTheArticle(string text, string[] expected) => AssertOffers(expected, _german, text);

    [Theory]
    [MemberData(nameof(EnglishStarts))]
    public void Suggest_EnglishStart_OffersTheArticle(string text, string[] expected) => AssertOffers(expected, _english, text);

    [Fact]
    public void Suggest_To_OffersTomatoesFirst() => Assert.Equal("Tomaten", _german.Suggest("to", Count)[0].Text);

    [Fact]
    public void Suggest_StartOfASynonym_OffersTheSynonym() => Assert.Equal("Paradeiser", _german.Suggest("parad", Count)[0].Text);

    [Theory]
    [InlineData("w", "Toilettenpapier")]
    [InlineData("e", "Kartoffeln")]
    [InlineData("h", "Havarti")]
    public void Suggest_SingleLetter_OffersNoMisspelledOrRareWords(string text, string unexpected) => Assert.DoesNotContain(unexpected, _german.Suggest(text, 6).Select(word => word.Text));

    [Fact]
    public void Suggest_LaterWordOfAPhrase_OffersThePhrase() => Assert.Contains("Pommes frites", _german.Suggest("frit", Count).Select(word => word.Text));

    [Fact]
    public void Suggest_SeveralWordsOfAnArticle_OffersTheArticleOnce()
    {
        var suggestions = _german.Suggest("tom", 10);

        Assert.Equal(suggestions.Count, suggestions.Select(word => word.Article.Id).Distinct().Count());
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("xqz")]
    [InlineData("🍅")]
    public void Suggest_NothingFitting_OffersNothing(string text) => Assert.Empty(_german.Suggest(text, Count));

    private static void AssertOffers(string[] expected, SuggestionService suggestions, string text)
        => Assert.NotEmpty(expected.Intersect(suggestions.Suggest(text, Count).Select(word => word.Article.Id)));
}
