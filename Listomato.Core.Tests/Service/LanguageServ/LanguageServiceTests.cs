using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.SettingsServ;

namespace Listomato.Core.Tests.Service.LanguageServ;

public sealed class LanguageServiceTests
{
    [Theory]
    [InlineData("de", null, "de")]
    [InlineData("en", null, "en")]
    [InlineData("fr", null, "en")]
    [InlineData("de", "en", "en")]
    [InlineData("fr", "de", "de")]
    [InlineData("de", "xx", "en")]
    [InlineData("de-AT", null, "de")]
    [InlineData("DE-de", null, "de")]
    [InlineData("xx de-CH", null, "de")]
    [InlineData("", null, "en")]
    public async Task Code_IsTheOneOfTheSettingsOrTheDeviceIfTheAppIsTranslatedToIt(string device, string? setting, string expected)
    {
        var core = await TestCore.StartAsync(device);
        core.Get<ISettingsService>().Update(settings => settings with { Language = setting });

        Assert.Equal(expected, (await core.RestartAsync()).Get<ILanguageService>().Language.Code);
    }
}
