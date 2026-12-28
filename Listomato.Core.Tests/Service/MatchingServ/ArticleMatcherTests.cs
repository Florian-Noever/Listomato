using Listomato.Core.Data.Matching;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class ArticleMatcherTests
{
    private static readonly ArticleMatcher _german = new(TestLanguage.CreateIndex(TestLanguage.German));
    private static readonly ArticleMatcher _english = new(TestLanguage.CreateIndex(TestLanguage.English));

    public static TheoryData<string, string[]> GermanTypos => TestLanguage.ReadCases(TestLanguage.German, "typos.txt");
    public static TheoryData<string, string[]> GermanPhrases => TestLanguage.ReadCases(TestLanguage.German, "phrases.txt");
    public static TheoryData<string> GermanUnknownWords => [.. TestLanguage.ReadLines(TestLanguage.German, "unknown.txt")];
    public static TheoryData<string, string[]> EnglishTypos => TestLanguage.ReadCases(TestLanguage.English, "typos.txt");
    public static TheoryData<string, string[]> EnglishPhrases => TestLanguage.ReadCases(TestLanguage.English, "phrases.txt");

    [Theory]
    [MemberData(nameof(GermanTypos))]
    [MemberData(nameof(GermanPhrases))]
    public void Match_GermanEntry_FindsTheArticle(string text, string[] expected) => AssertArticle(expected, _german.Match(text));

    [Theory]
    [MemberData(nameof(EnglishTypos))]
    [MemberData(nameof(EnglishPhrases))]
    public void Match_EnglishEntry_FindsTheArticle(string text, string[] expected) => AssertArticle(expected, _english.Match(text));

    [Theory]
    [MemberData(nameof(GermanUnknownWords))]
    public void Match_WordOutsideTheCatalogue_FindsNothing(string text) => Assert.Null(_german.Match(text));

    [Theory]
    [InlineData("Radichio", "endive")]
    [InlineData("kleine", null)]
    [InlineData("würde", null)]
    [InlineData("frischer", null)]
    public void Match_RareWord_NeedsALongTextToBeMeant(string text, string? expected) => Assert.Equal(expected, _german.Match(text)?.Word.Article.Id);

    [Theory]
    [InlineData("Tomaten", MatchKind.Spelling)]
    [InlineData("  äpfel ", MatchKind.Spelling)]
    [InlineData("creme fraiche", MatchKind.Spelling)]
    [InlineData("Kaese", MatchKind.Spelling)]
    [InlineData("Avocadoes", MatchKind.Spelling)]
    [InlineData("Schokoladen", MatchKind.Stem)]
    [InlineData("Tomaten passiert", MatchKind.Stem)]
    [InlineData("reife Tomaten", MatchKind.Part)]
    [InlineData("Bio passierte Tomaten", MatchKind.Part)]
    [InlineData("Tomatensuppen", MatchKind.Compound)]
    [InlineData("vegane Tomatensuppen", MatchKind.Compound)]
    [InlineData("Partytomaten", MatchKind.UncertainCompound)]
    [InlineData("reife Partytomaten", MatchKind.UncertainCompound)]
    [InlineData("Tomtaen", MatchKind.Typo)]
    public void Match_Entry_TellsHowItWasRecognized(string text, MatchKind expected) => Assert.Equal(expected, _german.Match(text)?.Kind);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!?")]
    [InlineData("42")]
    [InlineData("🍅")]
    public void Match_TextWithoutWords_FindsNothing(string text) => Assert.Null(_german.Match(text));

    [Fact]
    public void Match_VeryLongText_FindsNothing() => Assert.Null(_german.Match(new string('x', 500)));

    private static void AssertArticle(string[] expected, ArticleMatch? match)
    {
        if (expected.Length == 0)
            Assert.Null(match);
        else
            Assert.Contains(match?.Word.Article.Id, expected);
    }
}
