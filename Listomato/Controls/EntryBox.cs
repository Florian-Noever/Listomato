using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;

namespace Listomato.Controls;

/// <summary>
/// A text box that tells what was typed so far, including the word an on-screen keyboard is still composing.
/// <see cref="TextBox.Text"/> gets that word only once it is finished, which is too late for suggestions.
/// </summary>
public sealed class EntryBox : TextBox
{
    public static readonly DirectProperty<EntryBox, string> TypedTextProperty = AvaloniaProperty.RegisterDirect<EntryBox, string>(
        nameof(TypedText), box => box.TypedText, (box, value) => box.TypedText = value, unsetValue: "", defaultBindingMode: BindingMode.TwoWay);

    private const string PresenterName = "PART_TextPresenter";

    private TextPresenter? _presenter;
    private string _typedText = "";

    public string TypedText
    {
        get => _typedText;
        set
        {
            if (value != _typedText)
                Text = value;
        }
    }

    protected override Type StyleKeyOverride => typeof(TextBox);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_presenter is not null)
            _presenter.PropertyChanged -= OnPresenterPropertyChanged;

        base.OnApplyTemplate(e);
        _presenter = e.NameScope.Get<TextPresenter>(PresenterName);
        _presenter.PropertyChanged += OnPresenterPropertyChanged;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty)
            UpdateTypedText();
    }

    private void OnPresenterPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == TextPresenter.PreeditTextProperty)
            UpdateTypedText();
    }

    private void UpdateTypedText()
    {
        var text = Text ?? "";
        var composed = _presenter?.PreeditText ?? "";
        SetAndRaise(TypedTextProperty, ref _typedText, text.Insert(Math.Min(CaretIndex, text.Length), composed));
    }
}
