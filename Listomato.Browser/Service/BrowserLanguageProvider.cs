using Listomato.Core.Service.LanguageServ;

namespace Listomato.Browser.Service;

/// <summary>Tells the language of the browser, as the app runs without culture data there.</summary>
internal sealed class BrowserLanguageProvider : ISystemLanguageProvider
{
    private const char RegionSeparator = '-';

    public string Code { get; }

    /// <param name="languageTag">The language as browsers write it, such as "de-AT".</param>
    public BrowserLanguageProvider(string languageTag)
    {
        ArgumentNullException.ThrowIfNull(languageTag);
        Code = languageTag.Split(RegionSeparator)[0].ToLowerInvariant();
    }
}
