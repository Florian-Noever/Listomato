using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.SettingsServ;

namespace Listomato.Core.Tests.Service.LanguageServ;

public sealed class LanguageServiceTests
{
    [Theory]
    [InlineData("de", null, "de")]
    [InlineData("en", null, "en")]
    [InlineData("xx", null, "en")]
    [InlineData("de", "en", "en")]
    [InlineData("xx", "de", "de")]
    [InlineData("de", "xx", "en")]
    [InlineData("de-AT", null, "de")]
    [InlineData("DE-de", null, "de")]
    [InlineData("xx de-CH", null, "de")]
    [InlineData("", null, "en")]
    [InlineData("es-419", null, "es")]
    [InlineData("pt-BR", null, "pt-BR")]
    [InlineData("pt", null, "pt-BR")]
    [InlineData("pt-AO", null, "pt-PT")]
    [InlineData("zh-CN", null, "zh-Hans")]
    [InlineData("zh-TW", null, "zh-Hant")]
    [InlineData("zh-Hant-HK", null, "zh-Hant")]
    [InlineData("no-NO", null, "nb")]
    [InlineData("iw-IL", null, "he")]
    public async Task Code_IsTheOneOfTheSettingsOrTheDeviceIfTheAppIsTranslatedToIt(string device, string? setting, string expected)
    {
        var core = await TestCore.StartAsync(device);
        core.Get<ISettingsService>().Update(settings => settings with { Language = setting });

        Assert.Equal(expected, (await core.RestartAsync()).Get<ILanguageService>().Language.Code);
    }
}
