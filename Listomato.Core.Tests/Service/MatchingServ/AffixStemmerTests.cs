using Listomato.Core.Data.Catalog;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class AffixStemmerTests
{
    [Theory]
    [InlineData("berries", "berry")]
    [InlineData("tomatoes", "tomato")]
    [InlineData("eggs", "egg")]
    [InlineData("glass", "glass")]
    [InlineData("gas", "gas")]
    public void Stem_EnglishWord_LosesItsPlural(string word, string expected) => Assert.Equal(expected, new AffixStemmer(TestLanguage.Load(TestLanguage.English).Rules).Stem(word));

    [Theory]
    [InlineData("nudeln", "nudel")]
    [InlineData("gemahlener", "gemahl")]
    [InlineData("gemahlen", "gemahl")]
    [InlineData("nusse", "nuss")]
    [InlineData("nuss", "nuss")]
    [InlineData("erdbeereis", "erdbeereis")]
    public void Stem_GermanWord_LosesItsEndings(string word, string expected) => Assert.Equal(expected, new AffixStemmer(TestLanguage.Load(TestLanguage.German).Rules).Stem(word));

    [Theory]
    [InlineData("الخبز", "خبز")]
    [InlineData("تفاحات", "تفاح")]
    [InlineData("الله", "الله")]
    public void Stem_WordWithAPrefix_LosesIt(string word, string expected)
    {
        var rules = new LanguageRules { HeadPosition = HeadPosition.First, Prefixes = ["ال"], Endings = new Dictionary<string, string[]> { [""] = ["ات"] } };

        Assert.Equal(expected, new AffixStemmer(rules).Stem(word));
    }
}
