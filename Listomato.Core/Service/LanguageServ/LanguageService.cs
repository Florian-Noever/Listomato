using Listomato.Core.Repository.CatalogRepo;

namespace Listomato.Core.Service.LanguageServ;

public sealed class LanguageService : ILanguageService
{
    public const string FallbackCode = "en";

    public string Code { get; }

    public LanguageService(ISystemLanguageProvider system, ICatalogRepository catalog)
    {
        Code = catalog.LanguageCodes.Contains(system.Code) ? system.Code : FallbackCode;
    }
}
