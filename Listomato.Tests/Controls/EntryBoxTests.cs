using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Listomato.Controls;

namespace Listomato.Tests.Controls;

public sealed class EntryBoxTests
{
    private readonly EntryBox _box = new();
    private readonly TextPresenter _presenter;

    public EntryBoxTests()
    {
        new Window { Content = _box }.Show();
        _presenter = _box.GetVisualDescendants().OfType<TextPresenter>().Single();
    }

    [AvaloniaFact]
    public void TypedText_WordStillBeingComposed_IncludesItAtTheCaret()
    {
        _box.Text = "Rote ";
        _box.CaretIndex = _box.Text.Length;

        _presenter.PreeditText = "Be";

        Assert.Equal("Rote Be", _box.TypedText);
        Assert.Equal("Rote ", _box.Text);
    }

    [AvaloniaFact]
    public void TypedText_ComposedWordFinished_IsTheText()
    {
        _presenter.PreeditText = "Bete";

        _presenter.PreeditText = null;
        _box.Text = "Bete";

        Assert.Equal("Bete", _box.TypedText);
    }

    [AvaloniaFact]
    public void TypedText_Set_ReplacesTheText()
    {
        _box.Text = "Milch";

        _box.TypedText = "";

        Assert.Equal("", _box.Text);
    }
}
