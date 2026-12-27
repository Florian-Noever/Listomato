using Avalonia;
using Avalonia.Styling;

using Listomato.Core.Data.Settings;

namespace Listomato.Service.ThemeServ;

public sealed class ThemeService : IThemeService
{
    public void Apply(AppTheme theme) => Application.Current?.RequestedThemeVariant = theme switch
    {
        AppTheme.System => ThemeVariant.Default,
        AppTheme.Light => ThemeVariant.Light,
        AppTheme.Dark => ThemeVariant.Dark,
        _ => throw new NotSupportedException($"Unsupported theme: {theme}"),
    };
}
