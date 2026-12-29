using Listomato.Core.Data.Catalog;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.SettingsServ;

namespace Listomato.Core.Service.LanguageServ;

public sealed class LanguageService : ILanguageService
{
    public const string FallbackCode = "en";

    private const char TagSeparator = '-';

    public LanguageInfo Language { get; }

    public LanguageService(ISettingsService settings, ISystemLanguageProvider system, ICatalogRepository catalog)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(catalog);

        var wanted = settings.Current.Language is { } chosen ? [chosen] : system.Tags;
        Language = wanted.Append(FallbackCode).Select(tag => Find(catalog.Languages, tag)).OfType<LanguageInfo>().First();
    }

    /// <summary>Finds the language of a tag by leaving out more and more of its end: "zh-Hant-HK" is served by "zh-Hant", and "es-MX" by "es".</summary>
    private static LanguageInfo? Find(IReadOnlyList<LanguageInfo> languages, string tag)
    {
        for (var code = tag; code.Length > 0; code = code[..Math.Max(0, code.LastIndexOf(TagSeparator))])
            if (languages.FirstOrDefault(language => language.IsCalled(code)) is { } language)
                return language;

        return null;
    }
}
