using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;

using Listomato.Core.Data.Settings;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Views;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Views;

public sealed class AppViewTests : IDisposable
{
    private readonly MainWindow _window;

    public AppViewTests()
    {
        var store = new MemoryAppDataStore();
        App.ConfigurePlatformServices = services => TestServices.UseIsolatedPlatform(services, TestServices.German, store);
        App.RestartAsync().GetAwaiter().GetResult();
        _window = new MainWindow { Content = new AppView() };
        _window.Show();
        HeadlessInput.Render();
    }

    public void Dispose()
    {
        _window.Close();
        App.ConfigurePlatformServices = null;
        Application.Current?.RequestedThemeVariant = ThemeVariant.Default;
    }

    [AvaloniaFact]
    public async Task Language_Changed_ShowsTheAppAnewInThatLanguage()
    {
        App.Services.GetRequiredService<IShoppingListService>().Add("Milch");
        var german = GetTitle();

        App.Services.GetRequiredService<ISettingsService>().Update(settings => settings with { Language = TestServices.English });
        await HeadlessInput.SettleAsync();

        Assert.Equal(("Einkaufsliste", "Shopping list"), (german, GetTitle()));
        Assert.Single(App.Services.GetRequiredService<IShoppingListService>().Current.Items);
    }

    [AvaloniaTheory]
    [InlineData(AppTheme.Dark, "Dark")]
    [InlineData(AppTheme.Light, "Light")]
    public void Theme_Changed_TakesEffectRightAway(AppTheme theme, string expected)
    {
        App.Services.GetRequiredService<ISettingsService>().Update(settings => settings with { Theme = theme });

        Assert.Equal(expected, _window.ActualThemeVariant.Key);
    }

    [AvaloniaFact]
    public void Receive_WhileTheAppIsOpen_ShowsTheList()
    {
        App.Receive("Milch\nBrot");
        HeadlessInput.Render();

        Assert.Single(_window.GetVisualDescendants().OfType<ImportView>());
        Assert.Null(App.TakeReceivedText());
    }

    private string GetTitle() => _window.GetVisualDescendants().OfType<HeaderView>().Single().GetVisualDescendants().OfType<Avalonia.Controls.TextBlock>().First().Text ?? "";
}
