using Listomato.Core.Service.LanguageServ;

namespace Listomato.Browser.Service;

/// <summary>Tells the languages of the browser, as the app runs without culture data there.</summary>
internal sealed class BrowserLanguageProvider : ISystemLanguageProvider
{
    private const char Separator = ',';

    public IReadOnlyList<string> Tags { get; }

    /// <param name="languageTags">The preferred languages of the user, such as "de-AT,en".</param>
    public BrowserLanguageProvider(string languageTags)
    {
        ArgumentNullException.ThrowIfNull(languageTags);
        Tags = languageTags.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
