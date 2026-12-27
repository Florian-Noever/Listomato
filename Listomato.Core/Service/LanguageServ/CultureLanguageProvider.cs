using System.Globalization;

namespace Listomato.Core.Service.LanguageServ;

public sealed class CultureLanguageProvider : ISystemLanguageProvider
{
    public string Code => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
}
