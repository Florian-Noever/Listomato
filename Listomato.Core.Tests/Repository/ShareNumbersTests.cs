using System.Security.Cryptography;
using System.Text;

using Listomato.Core.Repository.CatalogRepo;

namespace Listomato.Core.Tests.Repository;

public sealed class ShareNumbersTests
{
    private const string FrozenHash = "7874310238e48735781cca17079221728a0d60e475b433aa8ea4da92809a806c";

    private readonly EmbeddedCatalogRepository _catalog = new();

    /// <summary>Links in use hold these numbers. New articles are shared as text instead of being added here.</summary>
    [Fact]
    public void LoadShareNumbers_IsFrozen()
    {
        var numbers = _catalog.LoadShareCode().Numbers;

        Assert.Equal(FrozenHash, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(',', numbers.Articles.Concat(numbers.Units))))));
    }

    [Fact]
    public void LoadShareNumbers_NamesOnlyWhatEveryLanguageKnows()
    {
        var numbers = _catalog.LoadShareCode().Numbers;

        Assert.Equal(numbers.Articles.Count, numbers.Articles.Distinct().Count());
        Assert.All(_catalog.Languages.Select(language => _catalog.LoadLanguage(language.Code)), language =>
        {
            Assert.Empty(numbers.Articles.Except(language.Words.Select(word => word.Article.Id)));
            Assert.Empty(numbers.Units.Except(language.Amounts.Units.Select(unit => unit.Id)));
        });
    }
}
