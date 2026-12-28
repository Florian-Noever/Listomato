using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class SuggestionServiceTests
{
    private const int Count = 3;

    private const int LongCount = 6;

    private static readonly ISuggestionService _german = Create(TestLanguage.German);
    private static readonly ISuggestionService _english = Create(TestLanguage.English);

    public static TheoryData<string, string[]> GermanStarts => TestLanguage.ReadCases(TestLanguage.German, "starts.txt");
    public static TheoryData<string, string[]> EnglishStarts => TestLanguage.ReadCases(TestLanguage.English, "starts.txt");

    [Theory]
    [MemberData(nameof(GermanStarts))]
    public void Suggest_GermanStart_OffersTheArticle(string text, string[] expected) => AssertOffers(expected, _german, text);

    [Theory]
    [MemberData(nameof(EnglishStarts))]
    public void Suggest_EnglishStart_OffersTheArticle(string text, string[] expected) => AssertOffers(expected, _english, text);

    [Fact]
    public void Suggest_To_OffersTomatoesFirst() => Assert.Equal("Tomaten", _german.Suggest("to", Count)[0].Name);

    [Fact]
    public void Suggest_StartOfASynonym_OffersTheSynonym() => Assert.Equal("Paradeiser", _german.Suggest("parad", Count)[0].Name);

    [Theory]
    [InlineData("reblo", "Reblochon")]
    [InlineData("radic", "Radicchio")]
    [InlineData("radichi", "Radicchio")]
    public void Suggest_StartOfARareWord_OffersIt(string text, string expected) => Assert.Contains(expected, _german.Suggest(text, Count).Select(suggestion => suggestion.Name));

    [Theory]
    [InlineData("krat", "Kartoffeln")]
    [InlineData("bort", "Brot")]
    public void Suggest_MistypedStart_OffersTheUsualWordFirst(string text, string expected) => Assert.Equal(expected, _german.Suggest(text, Count)[0].Name);

    [Theory]
    [InlineData("w", "Toilettenpapier")]
    [InlineData("e", "Kartoffeln")]
    [InlineData("h", "Havarti")]
    public void Suggest_SingleLetter_OffersNoMisspelledOrRareWords(string text, string unexpected) => Assert.DoesNotContain(unexpected, _german.Suggest(text, LongCount).Select(suggestion => suggestion.Name));

    [Fact]
    public void Suggest_LaterWordOfAPhrase_OffersThePhrase() => Assert.Contains("Pommes frites", _german.Suggest("frit", Count).Select(suggestion => suggestion.Name));

    [Fact]
    public void Suggest_SeveralWordsOfAnArticle_OffersTheArticleOnce()
    {
        var suggestions = _german.Suggest("tom", 10);

        Assert.Equal(suggestions.Count, suggestions.Select(suggestion => suggestion.Article).Distinct().Count());
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("xqz")]
    [InlineData("🍅")]
    public void Suggest_NothingFitting_OffersNothing(string text) => Assert.Empty(_german.Suggest(text, Count));

    [Fact]
    public async Task Suggest_WhatTheUserBuysOften_MovesUp()
    {
        var core = await TestCore.StartAsync();
        var suggestions = core.Get<ISuggestionService>();
        var before = suggestions.Suggest("to", LongCount).Select(suggestion => suggestion.Name).ToList();

        Buy(core, "Tofu", times: 6);
        var after = suggestions.Suggest("to", LongCount).Select(suggestion => suggestion.Name).ToList();

        Assert.True(before.IndexOf("Tofu") > 0);
        Assert.Equal("Tofu", after[0]);
        Assert.Contains("Tomaten", after);
    }

    [Theory]
    [InlineData("Zaub")]
    [InlineData("oma")]
    public async Task Suggest_StartOfAnOwnWord_OffersIt(string text)
    {
        var core = await TestCore.StartAsync();
        Buy(core, "Zaubertrank für Oma", times: 1);

        var suggestion = Assert.Single(core.Get<ISuggestionService>().Suggest(text, LongCount), suggestion => suggestion.Article is null);

        Assert.Equal("Zaubertrank für Oma", suggestion.Name);
    }

    [Fact]
    public async Task Suggest_OwnWordTheCatalogueHas_IsOfferedOnce()
    {
        var core = await TestCore.StartAsync();
        Buy(core, "Tomaten", times: 1);

        Assert.Single(core.Get<ISuggestionService>().Suggest("tomaten", LongCount), suggestion => suggestion.Name == "Tomaten");
    }

    private static void Buy(TestCore core, string name, int times)
    {
        for (var i = 0; i < times; i++)
        {
            core.Clock.Now += TimeSpan.FromDays(1);
            core.Get<IVocabularyService>().CountPurchase(name);
        }
    }

    private static SuggestionService Create(string language) => new(TestLanguage.CreateIndex(language), new NoVocabulary());

    private static void AssertOffers(string[] expected, ISuggestionService suggestions, string text)
        => Assert.NotEmpty(expected.Intersect(suggestions.Suggest(text, Count).Select(suggestion => suggestion.Article?.Id)));
}
