using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

using Listomato.Controls;
using Listomato.Core.Data.Settings;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;
using Listomato.Service.DensityServ;
using Listomato.Service.UpdateServ;
using Listomato.ViewModels;
using Listomato.Views;

using Material3.Avalonia.Controls;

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
        new DensityService().Apply(UiDensity.Compact);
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

    [AvaloniaFact]
    public async Task Language_ReadFromRightToLeft_MirrorsTheApp()
    {
        App.Services.GetRequiredService<ISettingsService>().Update(settings => settings with { Language = "ar" });
        await HeadlessInput.SettleAsync();
        var arabic = ((AppView)_window.Content!).FlowDirection;

        App.Services.GetRequiredService<ISettingsService>().Update(settings => settings with { Language = TestServices.English });
        await HeadlessInput.SettleAsync();

        Assert.Equal((FlowDirection.RightToLeft, FlowDirection.LeftToRight), (arabic, ((AppView)_window.Content!).FlowDirection));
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
    public void Density_IsRoomyUntilCompactIsChosen()
    {
        var settings = App.Services.GetRequiredService<ISettingsService>();
        App.Services.GetRequiredService<IShoppingListService>().Add("Milch");
        HeadlessInput.Render();
        var roomy = GetRowHeight();

        settings.Update(current => current with { Density = UiDensity.Compact });
        HeadlessInput.Render();
        var compact = GetRowHeight();
        settings.Update(current => current with { Density = UiDensity.Roomy });
        HeadlessInput.Render();

        Assert.True(roomy > compact, $"A roomy row is {roomy} high, a compact one {compact}.");
        Assert.Equal(roomy, GetRowHeight());
    }

    [AvaloniaFact]
    public void Receive_WhileTheAppIsOpen_ShowsTheList()
    {
        App.Receive("Milch\nBrot");
        HeadlessInput.Render();

        Assert.Single(_window.GetVisualDescendants().OfType<ImportView>());
        Assert.Null(App.TakeReceivedText());
    }

    [AvaloniaFact]
    public async Task Start_OfAReleasedDesktopApp_LooksForUpdatesOnceAndShowsThemInTheSettings()
    {
        var updates = new FakeUpdateService { Newer = new AppRelease { Version = "1.2.0", PageUrl = new Uri("https://github.com/Florian-Noever/Listomato/releases/tag/v1.2.0") } };
        var platform = App.ConfigurePlatformServices;
        App.ConfigurePlatformServices = services =>
        {
            platform?.Invoke(services);
            services.AddSingleton<IUpdateService>(updates);
            services.AddSingleton<IAppUpdater>(new FakeAppUpdater());
            services.AddSingleton<UpdateViewModel>();
        };

        await App.RestartAsync();
        HeadlessInput.Render();
        var message = _window.GetVisualDescendants().OfType<Snackbar>().Single().Message;
        App.Services.GetRequiredService<ISettingsService>().Update(settings => settings with { Language = TestServices.English });
        await HeadlessInput.SettleAsync();
        App.Services.GetRequiredService<HeaderViewModel>().OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();

        Assert.Equal("Version 1.2.0 ist da", message);
        Assert.Equal(1, updates.Checks);
        Assert.True(_window.GetVisualDescendants().OfType<UpdateView>().Single().IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Settings_WithoutUpdates_DoNotMentionThem()
    {
        App.Services.GetRequiredService<HeaderViewModel>().OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();

        Assert.False(_window.GetVisualDescendants().OfType<UpdateView>().Single().IsVisible);
    }

    private double GetRowHeight() => _window.GetVisualDescendants().OfType<ItemRow>().Single().Bounds.Height;

    private string GetTitle() => _window.GetVisualDescendants().OfType<HeaderView>().Single().GetVisualDescendants().OfType<Avalonia.Controls.TextBlock>().First().Text ?? "";
}
