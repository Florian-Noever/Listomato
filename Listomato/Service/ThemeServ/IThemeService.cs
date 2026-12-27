using Listomato.Core.Data.Settings;

namespace Listomato.Service.ThemeServ;

public interface IThemeService
{
    void Apply(AppTheme theme);
}
