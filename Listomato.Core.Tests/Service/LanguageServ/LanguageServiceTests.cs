using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.LanguageServ;

namespace Listomato.Core.Tests.Service.LanguageServ;

public sealed class LanguageServiceTests
{
    [Theory]
    [InlineData("de", "de")]
    [InlineData("en", "en")]
    [InlineData("fr", "en")]
    [InlineData("iv", "en")]
    public void Code_IsTheLanguageOfTheDeviceOrEnglish(string system, string expected)
        => Assert.Equal(expected, new LanguageService(new FixedLanguageProvider(system), new EmbeddedCatalogRepository()).Code);

    private sealed record FixedLanguageProvider(string Code) : ISystemLanguageProvider;
}
