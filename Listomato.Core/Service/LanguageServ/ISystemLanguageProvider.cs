namespace Listomato.Core.Service.LanguageServ;

/// <summary>Tells the language the user has set on the device.</summary>
public interface ISystemLanguageProvider
{
    /// <summary>The two-letter code of the language, such as "de".</summary>
    string Code { get; }
}
