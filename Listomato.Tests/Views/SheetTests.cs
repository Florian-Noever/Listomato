using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;
using Listomato.Service.BrowserServ;
using Listomato.Service.ClipboardServ;
using Listomato.ViewModels;
using Listomato.Views;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Views;

public sealed class SheetTests : IDisposable
{
    private readonly RecordingClipboardService _clipboard = new();
    private readonly RecordingBrowserService _browser = new();
    private readonly ServiceProvider _services;
    private readonly MainWindow _window;
    private readonly MainViewModel _main;
    private readonly IShoppingListService _lists;

    public SheetTests()
    {
        _services = TestServices.Create(configure: services => services.AddSingleton<IClipboardService>(_clipboard).AddSingleton<IBrowserService>(_browser));
        App.LoadStoredStateAsync(_services).GetAwaiter().GetResult();
        _main = _services.GetRequiredService<MainViewModel>();
        _lists = _services.GetRequiredService<IShoppingListService>();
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
    public void Lists_CreateSwitchRenameAndDelete()
    {
        _lists.Add("Milch");
        OpenLists();
        InvokeButton("Neue Liste");
        Enter("Name der Liste", "Baumarkt");
        InvokeButton("Speichern");
        _lists.Add("Schrauben");
        var created = Describe();

        OpenLists();
        Choose("Einkaufsliste");
        var switched = Describe();

        OpenLists();
        Edit("Baumarkt");
        Enter("Name der Liste", "Gartencenter");
        InvokeButton("Speichern");
        Edit("Gartencenter");
        InvokeButton("Löschen");
        var deleted = _lists.Lists.Count;
        HeadlessInput.Invoke(Find<Snackbar>().Single().GetVisualDescendants().OfType<Button>().Single());

        Assert.Equal("Baumarkt: 1 offen", created);
        Assert.Equal("Einkaufsliste: 1 offen", switched);
        Assert.Equal(1, deleted);
        Assert.Equal([null, "Gartencenter"], _lists.Lists.Select(list => list.Name));
        Assert.Equal("Einkaufsliste: 1 offen", Describe());
    }

    [AvaloniaFact]
    public void Lists_TheOnlyOne_CannotBeDeleted()
    {
        OpenLists();
        Edit("Einkaufsliste");

        Assert.False(FindButton("Löschen").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Save_WithoutAName_IsDisabledButReadable()
    {
        const double disabledOpacity = 0.38;
        OpenLists();
        InvokeButton("Neue Liste");

        var save = FindButton("Speichern");
        var label = save.GetVisualDescendants().OfType<TextBlock>().Single();
        var opacity = label.GetSelfAndVisualAncestors().TakeWhile(visual => visual != save).Aggregate(1.0, (product, visual) => product * visual.Opacity);

        Assert.False(save.IsEffectivelyEnabled);
        Assert.Equal(disabledOpacity, opacity, 0.01);
    }

    [AvaloniaFact]
    public void Share_NothingOpen_IsNotPossible()
    {
        var before = _main.Header.ShareCommand.CanExecute(null);
        var milk = _lists.Add("Milch").Item;
        var open = _main.Header.ShareCommand.CanExecute(null);
        _lists.SetChecked(milk.Id, isChecked: true);

        Assert.Equal((false, true, false), (before, open, _main.Header.ShareCommand.CanExecute(null)));
    }

    [AvaloniaFact]
    public void Share_CopiedLink_BringsTheListToAnotherDevice()
    {
        _lists.RenameList(_lists.Current.Id, "Grillabend");
        _lists.Add("Milch");
        _lists.Add("Zaubertrank");
        _main.Header.ShareCommand.Execute(null);
        HeadlessInput.Render();
        var hasCode = Find<SharingView>().Single().GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().First().Data is not null;
        InvokeButton("Link kopieren");
        _lists.RemoveChecked();
        _lists.Remove(_lists.Current.Items[0].Id);

        _main.Receive($"Schau mal: {Assert.Single(_clipboard.Texts)}");
        HeadlessInput.Render();
        var title = Find<ImportView>().Single().GetVisualDescendants().OfType<TextBlock>().First().Text;
        var names = Find<ImportView>().Single().GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToArray();
        InvokeButton("Als neue Liste speichern");

        Assert.True(hasCode);
        Assert.Equal("Grillabend", title);
        Assert.Empty(new[] { "Milch", "Zaubertrank" }.Except(names));
        Assert.Equal(2, _lists.Lists.Count);
        Assert.Equal(["Milch", "Zaubertrank"], _lists.Current.Items.Select(item => item.Name));
        Assert.False(_main.Sheets.IsOpen);
    }

    [AvaloniaFact]
    public void Receive_LinesOfAMessage_CanBeAddedToTheOpenList()
    {
        _lists.Add("Milch");

        _main.Receive("- 2 Milch\n- Brot");
        HeadlessInput.Render();
        InvokeButton("Zu „Einkaufsliste“ hinzufügen");

        Assert.Equal("2 offen", _main.Header.CountText);
        Assert.Equal(["Brot", "Milch, 2×"], _main.List.Sections.SelectMany(section => section.Items).Select(item => item.Description));
    }

    [AvaloniaFact]
    public void Receive_DamagedLink_SaysSo()
    {
        _main.Receive("https://florian-noever.github.io/Listomato/#list=abc");
        HeadlessInput.Render();

        Assert.Equal("Dieser Link ist beschädigt.", Find<Snackbar>().Single().Message);
        Assert.False(_main.Sheets.IsOpen);
    }

    [AvaloniaFact]
    public void Settings_ShowWhatIsSetAndKeepChanges()
    {
        _main.Header.OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();
        var settings = _services.GetRequiredService<SettingsViewModel>();
        var corrects = Find<SwitchSettingItem>().First();
        var before = (settings.Language.Name, settings.Theme.Name, settings.Density.Name, corrects.IsChecked);

        settings.Theme = settings.Themes[^1];
        settings.Density = settings.Densities[^1];
        corrects.IsChecked = false;

        Assert.Equal(("Wie Gerät", "Wie Gerät", "Geräumig", true), before);
        Assert.Equal(["Wie Gerät", .. _services.GetRequiredService<ICatalogRepository>().Languages.Select(language => language.Name)], settings.Languages.Select(language => language.Name));
        Assert.Equal(("Dunkel", "Kompakt", false), (settings.Theme.Name, settings.Density.Name, settings.CorrectsMistakes));
    }

    [AvaloniaFact]
    public void Settings_Feedback_OpensTheFormInTheBrowser()
    {
        _main.Header.OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();

        HeadlessInput.Invoke(Find<Button>().Single(button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == "Feedback geben"));

        Assert.StartsWith("https://github.com/Florian-Noever/Listomato/issues/new", Assert.Single(_browser.Pages).AbsoluteUri, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void Settings_LinkToThePrivacyPolicy()
    {
        _main.Header.OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();

        InvokeButton("Datenschutz");

        Assert.Equal([WebPages.PrivacyPolicy], _browser.Pages);
    }

    [AvaloniaFact]
    public void Settings_Licences_LinkToOpenFoodFactsAndItsLicence()
    {
        _main.Header.OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();
        InvokeButton("Lizenzen");

        InvokeButton("Open Food Facts");
        InvokeButton("Open Database License");

        Assert.Equal([WebPages.OpenFoodFacts, WebPages.OpenDatabaseLicense], _browser.Pages);
    }

    [AvaloniaFact]
    public void Settings_Licences_AreShownAndLeftAgain()
    {
        _main.Header.OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();

        InvokeButton("Lizenzen");
        var licences = Find<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text).ToArray();
        HeadlessInput.Invoke(Find<SettingsView>().Single().GetVisualDescendants().OfType<IconButton>().Single(button => button.IsEffectivelyVisible));

        Assert.Contains(licences, text => text?.Contains("Noto Emoji", StringComparison.Ordinal) == true);
        Assert.True(FindButton("Lizenzen").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Back_LeavesTheSecondPageFirstAndThenTheSheet()
    {
        OpenLists();
        InvokeButton("Neue Liste");

        var first = GoBack();
        var isOpen = _main.Sheets.IsOpen;
        var second = GoBack();

        Assert.Equal((true, true, true), (first, isOpen, second));
        Assert.False(_main.Sheets.IsOpen);
        Assert.False(GoBack());
    }

    [AvaloniaFact]
    public void Sheet_InALowWindow_StaysBelowTheStatusBar()
    {
        const double statusBar = 40;
        Find<MainView>().Single().SetValue(MainView.TopMarginProperty, new Thickness(0, statusBar, 0, 0));
        _window.Height = _window.MinHeight;
        _lists.Add("Milch");

        _main.List.EditCommand.Execute(_main.List.Sections[0].Items[0]);
        _services.GetRequiredService<ItemEditorViewModel>().ChooseIconCommand.Execute(null);
        HeadlessInput.Render();

        var sheet = Find<Border>().Single(border => border.Name == BottomSheet.PartSheet);
        Assert.Equal(new Rect(0, statusBar, _window.Width, _window.Height - statusBar), sheet.Bounds);
    }

    [AvaloniaFact]
    public void Sheet_InALowWindow_CanBeScrolled()
    {
        _window.Height = 420;
        _lists.Add("Milch");
        _main.Header.ShareCommand.Execute(null);
        HeadlessInput.Render();
        var scroller = Find<SharingView>().Single().FindAncestorOfType<ScrollViewer>();

        Assert.NotNull(scroller);
        Assert.True(scroller.Extent.Height > scroller.Viewport.Height);
        Assert.InRange(scroller.Viewport.Height, 1, _window.Height);
    }

    /// <summary>Presses the back button of the system; the result tells whether the app has used it.</summary>
    private bool GoBack()
    {
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        _window.RaiseEvent(back);
        HeadlessInput.Render();
        return back.Handled;
    }

    private void OpenLists()
    {
        _main.Header.ChooseListCommand.Execute(null);
        HeadlessInput.Render();
    }

    private void Choose(string list) => HeadlessInput.Invoke(Find<Button>().Single(button => button is not IconButton && button.DataContext is ListChoice choice && choice.Name == list));

    private void Edit(string list) => HeadlessInput.Invoke(Find<IconButton>().Single(button => button.DataContext is ListChoice choice && choice.Name == list));

    private void Enter(string placeholder, string text) => Find<TextBox>().Single(box => box.IsEffectivelyVisible && box.PlaceholderText == placeholder).Text = text;

    private void InvokeButton(string text) => HeadlessInput.Invoke(FindButton(text));

    private Button FindButton(string text) => Find<Button>().Single(button => button.IsEffectivelyVisible && button.Content as string == text);

    private IEnumerable<T> Find<T>() => _window.GetVisualDescendants().OfType<T>();

    private string Describe() => $"{_main.Header.Title}: {_main.Header.CountText}";
}
