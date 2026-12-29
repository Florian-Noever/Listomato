using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;

using Listomato.Core.Data.Settings;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Service.DensityServ;
using Listomato.Views;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Views;

/// <summary>The window of the desktop app, whose header is its title bar on Windows.</summary>
public sealed class MainWindowTests : IDisposable
{
    private const double CaptionButtonsWidth = 3 * 46;
    private const double WideWindow = 1200;

    private readonly ServiceProvider _services;
    private readonly MainWindow _window;

    public MainWindowTests()
    {
        _services = TestServices.Create();
        App.LoadStoredStateAsync(_services).GetAwaiter().GetResult();
        _services.GetRequiredService<IShoppingListService>().Add("Milch");
        _window = new MainWindow { Content = _services.GetRequiredService<MainView>() };
        _window.Show();
        HeadlessInput.Render();
    }

    public void Dispose()
    {
        _window.Close();
        new DensityService().Apply(UiDensity.Compact);
        _services.Dispose();
    }

    [AvaloniaFact]
    public void TitleBar_IsDrawnByTheAppOnlyOnWindows() => Assert.Equal(OperatingSystem.IsWindows(), _window.ExtendClientAreaToDecorationsHint);

    [AvaloniaTheory]
    [InlineData(UiDensity.Compact)]
    [InlineData(UiDensity.Roomy)]
    public void CaptionButtons_AreAsHighAsTheHeader(UiDensity density)
    {
        DrawTitleBar();

        new DensityService().Apply(density);
        HeadlessInput.Render();

        Assert.Equal(Header.Bounds.Height, _window.ExtendClientAreaTitleBarHeightHint);
    }

    [AvaloniaFact]
    public void Header_InANarrowWindow_EndsBeforeTheCaptionButtons()
    {
        DrawTitleBar();

        _window.Width = _window.MinWidth;
        HeadlessInput.Render();

        Assert.True(GetBounds(SettingsButton).Right <= _window.MinWidth - CaptionButtonsWidth, $"The settings end at {GetBounds(SettingsButton).Right}.");
        Assert.True(GetBounds(TitleButton).Right <= GetBounds(ShareButton).Left, "The name of the list covers the button next to it.");
    }

    [AvaloniaFact]
    public void Header_InAMirroredLayout_StartsBeforeTheCaptionButtons()
    {
        DrawTitleBar();

        ((Control)_window.Content!).FlowDirection = FlowDirection.RightToLeft;
        _window.Width = _window.MinWidth;
        HeadlessInput.Render();

        Assert.True(GetBounds(TitleButton).Right <= _window.MinWidth - CaptionButtonsWidth, $"The name of the list ends at {GetBounds(TitleButton).Right}.");
        Assert.True(GetBounds(SettingsButton).Right < GetBounds(TitleButton).Left, "The settings are not at the other end.");
    }

    [AvaloniaFact]
    public void Header_InAWideWindow_StandsAboveTheList()
    {
        var before = Widen();
        DrawTitleBar();

        Assert.Equal(before, Widen());
        Assert.InRange(GetBounds(SettingsButton).Right, 0, GetBounds(Items).Right);
    }

    [AvaloniaFact]
    public void Header_UnderTheTitleBarOfTheSystem_UsesTheWholeWidth()
    {
        _window.Width = _window.MinWidth;
        _window.ExtendClientAreaToDecorationsHint = false;
        HeadlessInput.Render();

        Assert.InRange(GetBounds(SettingsButton).Right, _window.MinWidth - 16, _window.MinWidth);
    }

    private HeaderView Header => _window.GetVisualDescendants().OfType<HeaderView>().Single();

    private Control Items => _window.GetVisualDescendants().OfType<Listomato.Controls.ItemRow>().First();

    private Button TitleButton => Header.GetVisualDescendants().OfType<Button>().First(button => button is not IconButton);

    private IconButton ShareButton => Header.GetVisualDescendants().OfType<IconButton>().First();

    private IconButton SettingsButton => Header.GetVisualDescendants().OfType<IconButton>().Last();

    /// <summary>Opens the app as Windows does. The headless platform draws no title bar, so this only makes the room for one.</summary>
    private void DrawTitleBar()
    {
        _window.ExtendClientAreaToDecorationsHint = true;
        _window.Classes.Add(MainWindow.TitleBarClass);
        _window.Content = _services.GetRequiredService<MainView>();
        HeadlessInput.Render();
    }

    private (double Left, double Right) Widen()
    {
        _window.Width = WideWindow;
        HeadlessInput.Render();
        return (GetBounds(TitleButton).Left, GetBounds(SettingsButton).Right);
    }

    /// <summary>Where the control is in the window. The first corner of a mirrored one is on the right.</summary>
    private Rect GetBounds(Control control)
        => new Rect(control.TranslatePoint(default, _window) ?? default, control.TranslatePoint(new Point(control.Bounds.Width, control.Bounds.Height), _window) ?? default).Normalize();
}
