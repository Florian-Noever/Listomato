using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Listomato.Controls;
using Listomato.ViewModels;
using Listomato.Views;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Views;

public sealed class MainViewTests : IDisposable
{
    private readonly ServiceProvider _services = TestServices.Create();
    private readonly MainWindow _window;
    private readonly MainViewModel _main;
    private readonly EntryBox _entry;

    public MainViewTests()
    {
        _main = _services.GetRequiredService<MainViewModel>();
        _window = _services.GetRequiredService<MainWindow>();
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
        HeadlessInput.Click(_entry);

        TypeItem("Milch");
        TypeItem("Brot");

        Assert.Equal(["Brot", "Milch"], GetRows().Select(row => AutomationPeerOf(row).GetName()));
        Assert.True(_entry.IsFocused);
        Assert.Equal("", _entry.Text ?? "");
    }

    [AvaloniaFact]
    public void Suggestion_Clicked_AddsItAndKeepsTheFocusInTheTextBox()
    {
        HeadlessInput.Click(_entry);
        HeadlessInput.Type(_window, "to");

        HeadlessInput.Click(Find<SuggestionChip>().First());

        Assert.Equal("Tomaten", AutomationPeerOf(Assert.Single(GetRows())).GetName());
        Assert.True(_entry.IsFocused);
    }

    [AvaloniaFact]
    public void Row_ClickedAnywhere_ChecksTheItem()
    {
        HeadlessInput.Click(_entry);
        TypeItem("Milch");

        HeadlessInput.Click(Assert.Single(GetRows()));

        Assert.Equal("0 offen · 1 erledigt", _main.CountText);
        Assert.True(Assert.Single(GetRows()).IsChecked);
    }

    [AvaloniaFact]
    public void Row_ForScreenReaders_IsOneCheckBoxWithTheNameOfTheItem()
    {
        HeadlessInput.Click(_entry);
        TypeItem("Milch");

        var row = AutomationPeerOf(Assert.Single(GetRows()));

        Assert.Equal((AutomationControlType.CheckBox, "Milch"), (row.GetAutomationControlType(), row.GetName()));
    }

    private void TypeItem(string text)
    {
        HeadlessInput.Type(_window, text);
        HeadlessInput.PressEnter(_window);
    }

    private IEnumerable<T> Find<T>() => _window.GetVisualDescendants().OfType<T>();

    private IEnumerable<CheckBox> GetRows() => Find<CheckBox>().Where(row => row.Classes.Contains("item"));

    private static AutomationPeer AutomationPeerOf(Control control) => ControlAutomationPeer.CreatePeerForElement(control);
}
