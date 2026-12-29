using System.Security.Cryptography;
using System.Text;

using Listomato.Core.Repository.CatalogRepo;

namespace Listomato.Core.Tests.Repository;

/// <summary>Links stay in chats for years, so what they are written with never changes. New articles are shared as text instead of getting a number.</summary>
public sealed class ShareCodeTests
{
    private const string NumbersHash = "3ed4c514276201ead303381dc2979a1d08a4a279c2b5bfa9d373caeb8ca653b5";
    private const string LetterCodesHash = "0887ff923643ee210bbc29f866942d725c359d54e583e3903172ffbcf1c27ae7";

    private readonly EmbeddedCatalogRepository _catalog = new();

    [Fact]
    public void LoadShareCode_Numbers_AreFrozen()
    {
        var numbers = _catalog.LoadShareCode().Numbers;

        Assert.Equal(NumbersHash, GetHash(numbers.Articles.Concat(numbers.Units)));
    }

    [Fact]
    public void LoadShareCode_LetterCodes_AreFrozen() => Assert.Equal(LetterCodesHash, GetHash(_catalog.LoadShareCode().LetterCodes.Select(charactersByBits => string.Join('\n', charactersByBits))));

    [Fact]
    public void LoadShareCode_Numbers_NameOnlyWhatEveryLanguageKnows()
    {
        var numbers = _catalog.LoadShareCode().Numbers;

        Assert.Distinct(numbers.Articles);
        Assert.All(_catalog.Languages.Select(language => _catalog.LoadLanguage(language.Code)), language =>
        {
            Assert.Empty(numbers.Articles.Except(language.Words.Select(word => word.Article.Id)));
            Assert.Empty(numbers.Units.Except(language.Amounts.Units.Select(unit => unit.Id)));
        });
    }

    private static string GetHash(IEnumerable<string> parts) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(',', parts))));
}
