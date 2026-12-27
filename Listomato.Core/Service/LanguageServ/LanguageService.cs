using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.SettingsServ;

namespace Listomato.Core.Service.LanguageServ;

public sealed class LanguageService : ILanguageService
{
    public const string FallbackCode = "en";

    public string Code { get; }

    public LanguageService(ISettingsService settings, ISystemLanguageProvider system, ICatalogRepository catalog)
    {
        var wanted = settings.Current.Language ?? system.Code;
        Code = catalog.LanguageCodes.Contains(wanted) ? wanted : FallbackCode;
    }
}
