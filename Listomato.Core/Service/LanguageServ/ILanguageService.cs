namespace Listomato.Core.Service.LanguageServ;

/// <summary>Chooses the language of the app: the one of the device, or English when the app is not translated to it.</summary>
public interface ILanguageService
{
    /// <summary>The two-letter code of the language, such as "de".</summary>
    string Code { get; }
}
