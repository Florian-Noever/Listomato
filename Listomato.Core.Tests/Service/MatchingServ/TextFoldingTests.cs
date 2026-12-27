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
    public void Fold_Text_DropsCaseAccentsAndPunctuation(string text, string expected) => Assert.Equal(expected, TextFolding.Fold(text));
}
