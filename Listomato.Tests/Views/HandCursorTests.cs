using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;

using Listomato.Controls;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Service.UpdateServ;
using Listomato.ViewModels;
using Listomato.Views;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Views;

/// <summary>Everything a user can click shows the hand cursor: in the list, in every sheet, and in the lists that drop down.</summary>
public sealed class HandCursorTests : IDisposable
{
    private const string HandCursor = nameof(StandardCursorType.Hand);

    private static readonly Dictionary<string, Action<MainViewModel, IServiceProvider>> _sheets = new()
    {
        ["lists"] = (main, _) => main.Header.ChooseListCommand.Execute(null),
        ["new list"] = (_, services) => services.GetRequiredService<ListPickerViewModel>().CreateCommand.Execute(null),
        ["item"] = (main, _) => main.List.EditCommand.Execute(main.List.Sections[0].Items[0]),
        ["symbols"] = (_, services) => services.GetRequiredService<ItemEditorViewModel>().ChooseIconCommand.Execute(null),
        ["sharing"] = (main, _) => main.Header.ShareCommand.Execute(null),
        ["received list"] = (main, _) => main.Receive("Milch\nBrot"),
        ["settings"] = (main, _) => main.Header.OpenSettingsCommand.Execute(null),
        ["licences"] = (_, services) => services.GetRequiredService<SettingsViewModel>().ShowLicencesCommand.Execute(null),
        ["year"] = (_, services) => services.GetRequiredService<SettingsViewModel>().ShowYearCommand.Execute(null),
    };

    private readonly ServiceProvider _services;
    private readonly MainViewModel _main;
    private readonly MainWindow _window;

    public HandCursorTests()
    {
        _services = TestServices.Create(configure: services => services
            .AddSingleton<IUpdateService>(new FakeUpdateService())
            .AddSingleton<IAppUpdater>(new FakeAppUpdater { CanInstallUpdates = true })
            .AddSingleton<UpdateViewModel>());
        App.LoadStoredStateAsync(_services).GetAwaiter().GetResult();
        _main = _services.GetRequiredService<MainViewModel>();
        _services.GetRequiredService<IShoppingListService>().Add("Milch");
        _window = new MainWindow { Content = _services.GetRequiredService<MainView>() };
        _window.Show();
        HeadlessInput.Render();
    }

    public void Dispose()
    {
        _window.Close();
        _services.Dispose();
    }

    [AvaloniaFact]
    public void List_WithSuggestions_ShowsTheHandCursor()
    {
        _main.Entry.Input = "br";
        HeadlessInput.Render();

        Assert.NotEmpty(Find<SuggestionChip>());
        Assert.NotEmpty(Find<ItemRow>());
        Assert.Empty(FindWithoutHand());
    }

    [AvaloniaFact]
    public void Sheets_ShowTheHandCursor()
    {
        var withoutHand = new List<string>();
        foreach (var (name, open) in _sheets)
        {
            open(_main, _services);
            HeadlessInput.Render();
            withoutHand.AddRange(FindWithoutHand().Select(control => $"{name}: {control}"));
        }

        Assert.Empty(withoutHand);
    }

    [AvaloniaFact]
    public void DropDownLists_ShowTheHandCursorOnTheirOptions()
    {
        _main.Header.OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();
        var choice = Find<ComboBox>().First(box => box.IsEffectivelyVisible);

        choice.IsDropDownOpen = true;
        HeadlessInput.Render();
        var options = Enumerable.Range(0, choice.ItemCount).Select(choice.ContainerFromIndex).OfType<ComboBoxItem>().ToArray();

        Assert.NotEmpty(options);
        Assert.All(options, option => Assert.Equal(HandCursor, option.Cursor?.ToString()));
        choice.IsDropDownOpen = false;
    }

    [AvaloniaTheory]
    [InlineData("CaptionButton")]
    [InlineData("CloseCaptionButton")]
    public void CaptionButtons_ShowTheHandCursor(string theme)
    {
        var button = new Button { Theme = Assert.IsType<ControlTheme>(Application.Current?.FindResource(theme)) };

        _window.Content = button;
        HeadlessInput.Render();

        Assert.Equal(HandCursor, button.Cursor?.ToString());
    }

    private IEnumerable<T> Find<T>() => _window.GetVisualDescendants().OfType<T>();

    private IEnumerable<string> FindWithoutHand()
        => Find<Control>()
            .Where(IsClickable)
            .Where(control => control.Cursor?.ToString() != HandCursor)
            .Select(control => $"{control.GetType().Name} {string.Join('.', control.Classes)} \"{(control as ContentControl)?.Content ?? control.Name}\"");

    /// <summary>The arrows that scroll a list keep the arrow cursor, as on every platform.</summary>
    private static bool IsClickable(Control control)
        => control is Button or ComboBox or ComboBoxItem or SwitchSettingItem
            && control is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true, IsHitTestVisible: true }
            && !control.GetVisualAncestors().OfType<ScrollBar>().Any();
}
