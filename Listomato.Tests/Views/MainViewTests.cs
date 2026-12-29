using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

using Listomato.Controls;
using Listomato.Service.IconServ;
using Listomato.ViewModels;
using Listomato.Views;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Views;

public sealed class MainViewTests : IDisposable
{
    private static readonly Vector _farLeft = new(-260, 4);
    private static readonly Vector _farRight = new(260, -4);

    private static readonly TimeSpan _longPress = TimeSpan.FromMilliseconds(800);
    private static readonly TimeSpan _longerThanAnyTest = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan _slowTap = TimeSpan.FromMilliseconds(400);

    private readonly ServiceProvider _services = TestServices.Create();
    private readonly MainWindow _window;
    private readonly MainViewModel _main;
    private readonly ItemEditorViewModel _editor;
    private readonly EntryBox _entry;

    public MainViewTests()
    {
        App.LoadStoredStateAsync(_services).GetAwaiter().GetResult();
        _main = _services.GetRequiredService<MainViewModel>();
        _editor = _services.GetRequiredService<ItemEditorViewModel>();
        _window = new MainWindow { Content = _services.GetRequiredService<MainView>() };
        _window.Show();
        HeadlessInput.Render();
        _entry = Find<EntryBox>().Single();
    }

    public void Dispose()
    {
        _window.Close();
        _services.Dispose();
    }

    [AvaloniaFact]
    public void Enter_AfterTyping_AddsTheItemAndIsReadyForTheNext()
    {
        AddItems("Milch", "Brot");

        Assert.Equal(["Brot", "Milch"], GetNames());
        Assert.True(_entry.IsFocused);
        Assert.Equal("", _entry.Text ?? "");
    }

    [AvaloniaFact]
    public void Suggestion_Clicked_AddsItAndKeepsTheFocusInTheTextBox()
    {
        HeadlessInput.Click(_entry);
        HeadlessInput.Type(_window, "to");

        HeadlessInput.Click(Find<SuggestionChip>().First());

        Assert.Equal(["Tomaten"], GetNames());
        Assert.True(_entry.IsFocused);
    }

    [AvaloniaFact]
    public void Row_ClickedAnywhere_ChecksTheItem()
    {
        AddItems("Milch");

        HeadlessInput.Click(GetRow());

        Assert.Equal("0 offen · 1 erledigt", _main.Header.CountText);
        Assert.True(GetRow().IsChecked);
    }

    [AvaloniaFact]
    public void Row_ForScreenReaders_IsOneCheckBoxWithTheNameOfTheItem()
    {
        AddItems("Milch");

        var row = ControlAutomationPeer.CreatePeerForElement(GetRow());

        Assert.Equal((AutomationControlType.CheckBox, "Milch"), (row.GetAutomationControlType(), row.GetName()));
    }

    [AvaloniaFact]
    public async Task Row_SwipedLeft_IsDeletedAndCanBePutBack()
    {
        AddItems("Milch", "Brot");

        await HeadlessInput.SwipeAsync(GetRow("Milch"), _farLeft);
        var afterSwipe = GetNames();
        ClickSnackbar();

        Assert.Equal(["Brot"], afterSwipe);
        Assert.Equal(["Brot", "Milch"], GetNames());
    }

    [AvaloniaFact]
    public async Task Row_SwipedRight_OpensTheEditorAndStays()
    {
        AddItems("Milch");

        await HeadlessInput.SwipeAsync(GetRow(), _farRight);

        Assert.True(_main.Sheets.IsOpen);
        Assert.Equal("Milch", _editor.Name);
        Assert.Equal(["Milch"], GetNames());
        Assert.False(GetRow().IsChecked);
        Assert.False(Find<Border>().Single(border => border.Name == "PART_Back").IsVisible);
    }

    [AvaloniaFact]
    public async Task Row_InAMirroredLayout_IsSwipedTheOtherWayRound()
    {
        AddItems("Milch", "Brot");
        _window.FlowDirection = FlowDirection.RightToLeft;
        HeadlessInput.Render();

        await HeadlessInput.SwipeAsync(GetRow("Milch"), _farRight);
        var afterSwipe = GetNames();
        await HeadlessInput.SwipeAsync(GetRow("Brot"), _farLeft);

        Assert.Equal(["Brot"], afterSwipe);
        Assert.Equal("Brot", _editor.Name);
        Assert.Equal(["Brot"], GetNames());
    }

    [AvaloniaFact]
    public void Row_InAMirroredLayout_KeepsItsCheckAsItIs()
    {
        AddItems("Milch");
        _window.FlowDirection = FlowDirection.RightToLeft;
        HeadlessInput.Render();

        Assert.Equal((FlowDirection.RightToLeft, FlowDirection.LeftToRight), (GetRow().FlowDirection, Find<CheckBox>().Single(box => box.Name == "PART_Box").FlowDirection));
    }

    [AvaloniaFact]
    public async Task Row_SwipedSlowly_IsDeletedAndDoesNotOpenTheEditor()
    {
        AddItems("Milch");
        GetRow().HoldTime = _longerThanAnyTest;

        await HeadlessInput.SwipeAsync(GetRow(), _farLeft, isSlow: true);

        Assert.Empty(GetNames());
        Assert.False(_main.Sheets.IsOpen);
    }

    [AvaloniaFact]
    public async Task Row_SwipedOnASlowDevice_CountsTheWholeWay()
    {
        AddItems("Milch");
        GetRow().HoldTime = _longerThanAnyTest;

        await HeadlessInput.SwipeAsync(GetRow(), _farLeft, isSlow: true, steps: 2);

        Assert.Empty(GetNames());
    }

    [AvaloniaTheory]
    [InlineData(-60, 0)]
    [InlineData(60, 0)]
    [InlineData(-200, 180)]
    public async Task Row_SwipedNotFarEnoughOrDownwards_StaysAsItIs(double x, double y)
    {
        AddItems("Milch");
        GetRow().HoldTime = _longerThanAnyTest;

        await HeadlessInput.SwipeAsync(GetRow(), new Vector(x, y));

        Assert.False(GetRow().IsChecked);
        Assert.False(_main.Sheets.IsOpen);
    }

    [AvaloniaFact]
    public async Task Row_Held_OpensTheEditorWithoutCheckingTheItem()
    {
        AddItems("Milch");

        await HeadlessInput.HoldAsync(GetRow(), _longPress);

        Assert.True(_main.Sheets.IsOpen);
        Assert.Equal("Milch", _editor.Name);
        Assert.False(GetRow().IsChecked);
    }

    [AvaloniaFact]
    public async Task Row_TappedSlowly_IsCheckedAndNotEdited()
    {
        AddItems("Milch");
        GetRow().HoldTime = _longerThanAnyTest;

        await HeadlessInput.HoldAsync(GetRow(), _slowTap);
        await HeadlessInput.SettleAsync();

        Assert.True(GetRow().IsChecked);
        Assert.False(_main.Sheets.IsOpen);
    }

    [AvaloniaFact]
    public void Row_RightClicked_CanBeRenamed()
    {
        AddItems("Milch");

        HeadlessInput.RightClick(GetRow());
        _editor.Name = "Käse";
        _editor.SaveCommand.Execute(null);
        HeadlessInput.Render();

        Assert.Equal(["Käse"], GetNames());
        Assert.False(_main.Sheets.IsOpen);
        Assert.Equal("Kühlregal", _main.List.Sections[0].Name);
    }

    [AvaloniaFact]
    public void Row_ClickedAfterItWasEdited_IsCheckedAsUsual()
    {
        AddItems("Milch");
        HeadlessInput.RightClick(GetRow());
        HeadlessInput.Press(_window, PhysicalKey.Escape);

        HeadlessInput.Click(GetRow());

        Assert.True(GetRow().IsChecked);
    }

    [AvaloniaFact]
    public void Row_OnTheKeyboard_IsEditedWithF2AndDeletedWithDelete()
    {
        AddItems("Milch", "Brot");
        GetRow("Brot").Focus(NavigationMethod.Tab);

        HeadlessInput.Press(_window, PhysicalKey.F2);
        var wasOpen = _main.Sheets.IsOpen;
        HeadlessInput.Press(_window, PhysicalKey.Escape);
        HeadlessInput.Press(_window, PhysicalKey.Delete);

        Assert.True(wasOpen);
        Assert.False(_main.Sheets.IsOpen);
        Assert.Equal(["Milch"], GetNames());
        Assert.True(GetRow("Milch").IsFocused);
    }

    [AvaloniaFact]
    public void ClearDone_DeletesWhatIsCheckedAndCanBeUndone()
    {
        AddItems("Milch", "Brot", "Käse");
        HeadlessInput.Click(GetRow("Milch"));
        HeadlessInput.Click(GetRow("Käse"));

        HeadlessInput.Click(Find<Button>().Single(button => button.IsEffectivelyVisible && button.Content as string == _main.List.Texts.ClearDone));
        var afterClearing = GetNames();
        var message = Find<Snackbar>().Single().Message;
        ClickSnackbar();

        Assert.Equal(["Brot"], afterClearing);
        Assert.Equal("2 Artikel gelöscht", message);
        Assert.Equal("1 offen · 2 erledigt", _main.Header.CountText);
    }

    [AvaloniaFact]
    public void Enter_ForWhatIsListed_SaysSoInsteadOfAddingItTwice()
    {
        AddItems("Milch", "milch");

        Assert.Equal(["Milch"], GetNames());
        Assert.Equal("„Milch“ steht schon auf der Liste.", Find<Snackbar>().Single().Message);
    }

    [AvaloniaFact]
    public void Enter_InALongList_ScrollsToTheNewItem()
    {
        AddItems("Klopapier", "Seife", "Shampoo", "Deo", "Pflaster", "Windeln", "Hundefutter", "Kerzen", "Batterien", "Schwamm", "Alufolie", "Backpapier", "Blumen", "Müllbeutel", "Waschmittel");
        var scroller = GetRow("Seife").FindAncestorOfType<ScrollViewer>();
        Assert.NotNull(scroller);

        scroller.ScrollToEnd();
        AddItems("Tomaten");
        var afterFirst = scroller.Offset.Y;
        AddItems("Katzenfutter");

        Assert.True(afterFirst < GetRow("Tomaten").Bounds.Height);
        Assert.True(scroller.Offset.Y > scroller.Viewport.Height / 2);
    }

    [AvaloniaFact]
    public void Enter_WithATypingMistake_CorrectsItUntilThisIsUndone()
    {
        AddItems("3 Tomtaen");
        var corrected = GetNames();

        HeadlessInput.Click(Find<Snackbar>().Single().GetVisualDescendants().OfType<Button>().First());
        AddItems("Tomtaen");

        Assert.Equal(["Tomaten, 3×"], corrected);
        Assert.Equal(["Tomtaen, 3×"], GetNames());
    }

    [AvaloniaFact]
    public void Enter_ForMoreOfWhatIsListed_RaisesTheAmountUntilThisIsUndone()
    {
        AddItems("500 g Mehl", "1 kg Mehl");
        var raised = _main.List.Sections[0].Items[0].AmountText;

        HeadlessInput.Click(Find<Snackbar>().Single().GetVisualDescendants().OfType<Button>().First());

        Assert.Equal("1,5 kg", raised);
        Assert.Equal("500 g", _main.List.Sections[0].Items[0].AmountText);
    }

    [AvaloniaTheory]
    [InlineData("Mehl", "2 kg", "2 kg")]
    [InlineData("2 kg Mehl", "", "2 kg")]
    [InlineData("Mehl", "", null)]
    [InlineData("Mehl", "genug für zwei Kuchen", "genug für zwei Kuchen")]
    public void Editor_AmountInEitherField_IsShownInTheRow(string name, string amount, string? expected)
    {
        AddItems("500 g Mehl");
        HeadlessInput.RightClick(GetRow());

        _editor.Name = name;
        _editor.AmountText = amount;
        _editor.SaveCommand.Execute(null);

        var item = Assert.Single(_main.List.Sections[0].Items);
        Assert.Equal(("Mehl", expected), (item.Name, item.AmountText));
    }

    [AvaloniaFact]
    public async Task Editor_UnitChosenFromTheBox_IsShownInTheRow()
    {
        AddItems("3 Mais");
        HeadlessInput.RightClick(GetRow());
        await HeadlessInput.SettleAsync();
        var box = Find<ComboBox>().Single(box => AutomationProperties.GetName(box) == "Einheit" && box.IsEffectivelyVisible);
        var before = (box.SelectionBoxItem as UnitChoice)?.Name;

        HeadlessInput.Click(box);
        HeadlessInput.Type(_window, "do");
        HeadlessInput.Press(_window, PhysicalKey.Enter);
        _editor.SaveCommand.Execute(null);

        Assert.Equal("Ohne Einheit", before);
        Assert.Equal("3 Dosen", _main.List.Sections[0].Items[0].AmountText);
    }

    [AvaloniaFact]
    public void Editor_ChosenSymbolAndDepartment_AreUsedFromThenOn()
    {
        AddItems("Zaubertrank");
        HeadlessInput.RightClick(GetRow());

        _editor.ChooseIconCommand.Execute(null);
        HeadlessInput.Render();
        HeadlessInput.Invoke(Find<IconPickerView>().Single().GetVisualDescendants().OfType<Button>().First(button => button.DataContext is IconChoice { Name: "carrot" }));
        _editor.Department = _editor.Departments.First(department => department.Name == "Getränke");
        _editor.SaveCommand.Execute(null);
        HeadlessInput.Render();
        AddItems("zaubertränke");

        Assert.Equal("Getränke", Assert.Single(_main.List.Sections).Name);
        Assert.Same(_services.GetRequiredService<IIconService>().GetImage("carrot"), _main.List.Sections[0].Items[0].Icon);
    }

    [AvaloniaFact]
    public void IconPicker_SearchedByAWord_ShowsTheSymbolsOfItsArticles()
    {
        AddItems("Zaubertrank");
        HeadlessInput.RightClick(GetRow());
        _editor.ChooseIconCommand.Execute(null);
        var all = _editor.Picker.Choices.Count;

        _editor.Picker.Search = "hund";

        Assert.True(all > 200);
        Assert.Equal("dog-face", _editor.Picker.Choices[0].Name);
        Assert.InRange(_editor.Picker.Choices.Count, 1, 18);
    }

    private void AddItems(params string[] items)
    {
        HeadlessInput.Click(_entry);
        foreach (var item in items)
        {
            HeadlessInput.Type(_window, item);
            HeadlessInput.Press(_window, PhysicalKey.Enter);
        }
    }

    private void ClickSnackbar() => HeadlessInput.Click(Find<Snackbar>().Single().GetVisualDescendants().OfType<Button>().Single());

    private IEnumerable<T> Find<T>() => _window.GetVisualDescendants().OfType<T>();

    private string[] GetNames() => [.. Find<ItemRow>().Select(GetName)];

    private ItemRow GetRow() => Assert.Single(Find<ItemRow>());

    private ItemRow GetRow(string name) => Find<ItemRow>().Single(row => GetName(row) == name);

    private static string GetName(ItemRow row) => ControlAutomationPeer.CreatePeerForElement(row).GetName();
}
