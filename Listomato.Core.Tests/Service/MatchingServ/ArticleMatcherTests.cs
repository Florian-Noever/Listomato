using Listomato.Core.Data.Matching;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class ArticleMatcherTests
{
    private static readonly ArticleMatcher _german = Create(TestLanguage.German);

    public static TheoryData<string, string, string[]> Typos => TestLanguage.ReadCases("typos.txt");
    public static TheoryData<string, string, string[]> Phrases => TestLanguage.ReadCases("phrases.txt");
    public static TheoryData<string, string> UnknownWords => TestLanguage.ReadTexts("unknown.txt");

    [Theory]
    [MemberData(nameof(Typos))]
    [MemberData(nameof(Phrases))]
    public void Match_Entry_FindsTheArticle(string language, string text, string[] expected) => AssertArticle(expected, Create(language).Match(text));

    [Theory]
    [MemberData(nameof(UnknownWords))]
    public void Match_WordOutsideTheCatalogue_FindsNothing(string language, string text) => Assert.Null(Create(language).Match(text)?.Word.Text);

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
    [InlineData("Zucchinisuppen", MatchKind.Compound)]
    [InlineData("vegane Zucchinisuppen", MatchKind.Compound)]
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

    private static ArticleMatcher Create(string language) => new(TestLanguage.GetIndex(language));

    private static void AssertArticle(string[] expected, ArticleMatch? match)
    {
        if (expected.Length == 0)
            Assert.Null(match);
        else
            Assert.Contains(match?.Word.Article.Id, expected);
    }
}
