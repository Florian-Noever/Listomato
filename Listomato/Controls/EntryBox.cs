using System.Runtime.InteropServices;
using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace Listomato.Controls;

/// <summary>
/// A text box that tells what was typed so far, including the word an on-screen keyboard is still composing.
/// <see cref="TextBox.Text"/> gets that word only once it is finished, which is too late for suggestions.
/// </summary>
public sealed class EntryBox : TextBox
{
    public static readonly DirectProperty<EntryBox, string> TypedTextProperty = AvaloniaProperty.RegisterDirect<EntryBox, string>(
        nameof(TypedText), box => box.TypedText, (box, value) => box.TypedText = value, unsetValue: "", defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<ICommand?> PasteCommandProperty = AvaloniaProperty.Register<EntryBox, ICommand?>(nameof(PasteCommand));

    private const string PresenterName = "PART_TextPresenter";

    private TextPresenter? _presenter;
    private string _typedText = "";

    public EntryBox()
    {
        PastingFromClipboard += OnPasting;
    }

    public string TypedText
    {
        get => _typedText;
        set
        {
            if (value != _typedText)
                Text = value;
        }
    }

    /// <summary>Gets the pasted texts it can execute with, such as whole lists. All others are inserted as usual.</summary>
    public ICommand? PasteCommand
    {
        get => GetValue(PasteCommandProperty);
        set => SetValue(PasteCommandProperty, value);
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

    private async void OnPasting(object? sender, RoutedEventArgs e)
    {
        if (PasteCommand is not { } command || (e as PastingFromClipboardEventArgs)?.Clipboard is not { } clipboard)
            return;

        e.Handled = true;
        if (await ReadAsync(clipboard) is not { } text)
            return;

        if (command.CanExecute(text))
            command.Execute(text);
        else
            SelectedText = text.Trim();
    }

    /// <summary>Another app can keep the clipboard locked, and the user can deny the access to it; then there is nothing to paste.</summary>
    private static async Task<string?> ReadAsync(IClipboard clipboard)
    {
        try
        {
            return await clipboard.TryGetTextAsync();
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException or UnauthorizedAccessException or COMException)
        {
            return null;
        }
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
