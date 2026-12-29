using System.Globalization;

namespace Listomato.Core.Service.LanguageServ;

public sealed class CultureLanguageProvider : ISystemLanguageProvider
{
    public IReadOnlyList<string> Tags => [CultureInfo.CurrentUICulture.Name];
}
