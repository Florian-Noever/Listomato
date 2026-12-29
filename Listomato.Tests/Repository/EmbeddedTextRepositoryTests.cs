using Listomato.Core.Data.Catalog;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Repository.TextRepo;

namespace Listomato.Tests.Repository;

public sealed class EmbeddedTextRepositoryTests
{
    public static TheoryData<string> LanguageCodes => [.. new EmbeddedCatalogRepository().Languages.Select(language => language.Code)];

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void Load_EveryLanguageOfTheCatalogue_HasANameForEveryDepartment(string code)
        => Assert.Equal(Enum.GetValues<Department>(), new EmbeddedTextRepository().Load(code).Departments.Keys.Order());

    [Fact]
    public void Load_UnknownLanguage_Throws() => Assert.Throws<ArgumentException>(() => new EmbeddedTextRepository().Load("xx"));
}
