using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

using Listomato.Browser.Interop;
using Listomato.Service.KeyboardServ;

namespace Listomato.Browser.Service;

internal sealed class BrowserKeyboardService : IKeyboardService
{
    private static TextBox? FocusedTextBox
        => Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime { MainView: { } view }
            ? TopLevel.GetTopLevel(view)?.FocusManager?.GetFocusedElement() as TextBox
            : null;

    public void FinishWord() => KeyboardInterop.FinishWord();

    /// <summary>Puts text at the caret of the focused text box.</summary>
    public static void Insert(string text)
    {
        if (FocusedTextBox is { } box)
            box.SelectedText = text;
    }

    /// <summary>Puts text into the focused text box in place of the part between two positions.</summary>
    public static void Replace(string text, int start, int end)
    {
        if (FocusedTextBox is not { } box)
            return;

        box.SelectionStart = start;
        box.SelectionEnd = end;
        box.SelectedText = text;
    }
}
