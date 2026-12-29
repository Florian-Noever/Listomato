using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.LanguageServ;

/// <summary>Chooses the language of the app: the one from the settings, or else the one of the device, or English when the app is not translated to it.</summary>
public interface ILanguageService
{
    /// <summary>The language, which stays the same until the app is built anew.</summary>
    LanguageInfo Language { get; }
}
