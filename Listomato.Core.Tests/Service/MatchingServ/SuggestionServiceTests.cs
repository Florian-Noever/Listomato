using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class SuggestionServiceTests
{
    private const int Count = 3;

    private const int LongCount = 6;

    private static readonly ISuggestionService _german = Create(TestLanguage.German);

    public static TheoryData<string, string, string[]> Starts => TestLanguage.ReadCases("starts.txt");

    [Theory]
    [MemberData(nameof(Starts))]
    public void Suggest_Start_OffersTheArticle(string language, string text, string[] expected)
        => Assert.NotEmpty(expected.Intersect(Create(language).Suggest(text, Count).Select(suggestion => suggestion.Article?.Id)));

    /// <summary>Input methods show what was typed in other letters until a word is complete, and people without them type like that anyway.</summary>
    [Theory]
    [InlineData("ja", "ぎゅうに", "牛乳")]
    [InlineData("ja", "とm", "トマト")]
    [InlineData("ko", "톰", "토마토")]
    [InlineData("zh-Hans", "niu'nai", "牛奶")]
    [InlineData("zh-Hans", "西hong", "西红柿")]
    [InlineData("zh-Hant", "ㄋㄧㄡㄋ", "牛奶")]
    [InlineData("hi", "tamat", "टमाटर")]
    [InlineData("vi", "ca chu", "Cà chua")]
    public void Suggest_WhatIsShownBeforeTheWord_OffersTheWord(string language, string text, string expected)
        => Assert.Contains(expected, Create(language).Suggest(text, Count).Select(suggestion => suggestion.Name));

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

    [Theory]
    [InlineData("de", "jog", "Joghurt", "Jogurt")]
    [InlineData("en", "yog", "Yogurt", "Yoghurt")]
    [InlineData("fr", "confi", "Confiture", "Confitures")]
    public void Suggest_SeveralWordsForTheSame_OffersOne(string language, string text, string expected, string other)
    {
        var names = Create(language).Suggest(text, LongCount).Select(suggestion => suggestion.Name).ToList();

        Assert.Contains(expected, names);
        Assert.DoesNotContain(other, names);
    }

    [Theory]
    [InlineData("de", "pizza sa", "Pizza Salami")]
    [InlineData("de", "himb", "Himbeermarmelade")]
    [InlineData("en", "strawb", "Strawberry jam")]
    [InlineData("fr", "confiture de f", "Confiture de fraises")]
    [InlineData("ru", "йогурт с", "Йогурт с вишней")]
    public void Suggest_KindOfAnArticle_OffersIt(string language, string text, string expected)
        => Assert.Contains(expected, Create(language).Suggest(text, LongCount).Select(suggestion => suggestion.Name));

    [Fact]
    public void Suggest_SeveralKindsOfAnArticle_OffersEach()
        => Assert.True(Create("es").Suggest("mermelada de", LongCount).Count(suggestion => suggestion.Article?.Id == "jam") > 1);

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

    private static SuggestionService Create(string language) => new(TestLanguage.GetIndex(language), new NoVocabulary());
}
