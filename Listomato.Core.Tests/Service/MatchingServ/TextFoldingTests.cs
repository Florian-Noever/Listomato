using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class TextFoldingTests
{
    [Theory]
    [InlineData("Käse", "kase")]
    [InlineData("WEISSBROT", "weissbrot")]
    [InlineData("Weißbrot", "weissbrot")]
    [InlineData("Crème fraîche", "creme fraiche")]
    [InlineData("Ka\u0308se", "kase")]
    [InlineData("Żurek", "zurek")]
    [InlineData("  H-Milch,  1,5 % ", "h milch 1 5")]
    [InlineData("Яблоки", "яблоки")]
    [InlineData("!?", "")]
    [InlineData("Nước mắm", "nuoc mam")]
    [InlineData("İçecek, IŞIK, ılık", "icecek isik ilik")]
    [InlineData("Αυγό Ψωμιά φέτας", "αυγο ψωμια φετασ")]
    [InlineData("Мёд", "мед")]
    [InlineData("М’ясо", "мясо")]
    public void Fold_Text_DropsCaseAccentsAndPunctuation(string text, string expected) => Assert.Equal(expected, TextFolding.Fold(text));

    [Theory]
    [InlineData("ＡＢＣ　１２", "abc 12")]
    [InlineData("トマト", "とまと")]
    [InlineData("コーヒー", "こーひー")]
    [InlineData("٣ كَعْك", "3 كعك")]
    [InlineData("أرز إيراني", "ارز ايراني")]
    [InlineData("קילו לחם", "קילו לחמ")]
    [InlineData("ק״ג", "קג")]
    [InlineData("प्याज़", "प्याज")]
    [InlineData("आँवला", "आंवला")]
    [InlineData("২ কেজি", "2 কেজি")]
    [InlineData("น้ำปลา", "น้ำปลา")]
    public void Fold_TextInAnotherScript_KeepsWhatTellsWordsApart(string text, string expected) => Assert.Equal(expected, TextFolding.Fold(text));

    [Theory]
    [InlineData("톰", "토마토")]
    [InlineData("달", "닭고기")]
    [InlineData("고", "과자")]
    public void Fold_HalfTypedKoreanSyllable_IsTheStartOfTheWord(string typed, string word) => Assert.StartsWith(TextFolding.Fold(typed), TextFolding.Fold(word), StringComparison.Ordinal);

    [Fact]
    public void Clean_Text_KeepsAccents() => Assert.Equal("cà phê sữa 2", TextFolding.Clean("Cà phê, SỮA (２)"));
}
