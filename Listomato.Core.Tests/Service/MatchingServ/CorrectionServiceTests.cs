using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class CorrectionServiceTests
{
    private static readonly CorrectionService _german = Create(TestLanguage.German);
    private static readonly CorrectionService _english = Create(TestLanguage.English);

    [Theory]
    [InlineData("Tomtaen", "Tomaten")]
    [InlineData("kartofeln", "Kartoffeln")]
    [InlineData("Mlich", "Milch")]
    [InlineData("Majonäse", "Mayonnaise")]
    [InlineData("reife Tomtaen", "reife Tomaten")]
    public void Correct_ClearGermanMistake_WritesTheWordRight(string text, string expected) => Assert.Equal(expected, _german.Correct(text));

    [Theory]
    [InlineData("tomtoes", "Tomatoes")]
    [InlineData("ripe tomtoes", "ripe tomatoes")]
    [InlineData("Brocolli", "Broccoli")]
    public void Correct_ClearEnglishMistake_WritesTheWordRight(string text, string expected) => Assert.Equal(expected, _english.Correct(text));

    [Theory]
    [InlineData("vi", "sửa tươi", "Sữa tươi")]
    [InlineData("vi", "nhỏ", null)]
    [InlineData("ru", "помидорв", "Помидоры")]
    [InlineData("hi", "tamaatr", null)]
    [InlineData("zh-Hans", "牛肉面", null)]
    public void Correct_InAnotherScript_KeepsWhatIsMeant(string language, string text, string? expected) => Assert.Equal(expected, Create(language).Correct(text));

    [Theory]
    [InlineData("Tomaten")]
    [InlineData("Tomate")]
    [InlineData("reife Tomaten")]
    [InlineData("Cocktailtomaten")]
    [InlineData("Klorolle")]
    [InlineData("Zaubertrank")]
    [InlineData("Vase")]
    [InlineData("Heft")]
    [InlineData("")]
    public void Correct_NoMistake_LeavesItAsItIs(string text) => Assert.Null(_german.Correct(text));

    private static CorrectionService Create(string language)
        => new(TestLanguage.GetIndex(language), new ArticleMatcher(TestLanguage.GetIndex(language)), new NoVocabulary());
}
