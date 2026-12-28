using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Listomato.Views.Interop;

/// <summary>
/// Tells Windows about the minimize, maximize and close buttons the app draws into its title bar. Windows counts them as part of the
/// window frame, so it picks their cursor itself, and it opens its window layouts where a maximize button usually ends.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed partial class CaptionButtonInterop : IDisposable
{
    private const uint WmSetCursor = 0x0020;
    private const uint WmGetTitleBarInfoEx = 0x033F;
    private const int HtMinButton = 8;
    private const int HtMaxButton = 9;
    private const int HtClose = 20;
    private const int IdcHand = 32649;

    private static readonly nint _handCursor = LoadCursor(0, IdcHand);

    private readonly Window _window;

    public CaptionButtonInterop(Window window)
    {
        _window = window;
        Win32Properties.AddWndProcHookCallback(window, OnWindowMessage);
    }

    public void Dispose() => Win32Properties.RemoveWndProcHookCallback(_window, OnWindowMessage);

    private nint OnWindowMessage(nint window, uint message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case WmSetCursor when IsCaptionButton(GetHitTest(lParam)):
                handled = true;
                SetCursor(_handCursor);
                return 1;

            case WmGetTitleBarInfoEx:
                handled = true;
                var result = DefWindowProc(window, message, wParam, lParam);
                CorrectButtonBounds(lParam);
                return result;

            default:
                return 0;
        }
    }

    private static int GetHitTest(nint lParam) => (short)(lParam & 0xFFFF);

    private static bool IsCaptionButton(int hitTest) => hitTest is HtMinButton or HtMaxButton or HtClose;

    private unsafe void CorrectButtonBounds(nint titleBarInfo)
    {
        ref var info = ref Unsafe.AsRef<TitleBarInfo>((void*)titleBarInfo);
        foreach (var button in GetDrawnButtons())
        {
            if (GetElementIndex(button) is { } index)
                info.ElementBounds[index] = GetScreenBounds(button);
        }
    }

    /// <summary>The window draws its buttons in a layer above its content.</summary>
    private IEnumerable<Button> GetDrawnButtons()
        => _window.GetVisualParent()?.GetVisualChildren()
            .Where(layer => layer != _window)
            .SelectMany(layer => layer.GetVisualDescendants())
            .OfType<Button>() ?? [];

    private static int? GetElementIndex(Button button) => WindowDecorationProperties.GetElementRole(button) switch
    {
        WindowDecorationsElementRole.MinimizeButton => 2,
        WindowDecorationsElementRole.MaximizeButton => 3,
        WindowDecorationsElementRole.CloseButton => 5,
        _ => null,
    };

    private static ScreenBounds GetScreenBounds(Visual visual)
    {
        var start = visual.PointToScreen(default);
        var end = visual.PointToScreen(new Point(visual.Bounds.Width, visual.Bounds.Height));
        return new ScreenBounds(start.X, start.Y, end.X, end.Y);
    }

    [LibraryImport("user32.dll", EntryPoint = "LoadCursorW")]
    private static partial nint LoadCursor(nint instance, nint cursorName);

    [LibraryImport("user32.dll")]
    private static partial nint SetCursor(nint cursor);

    [LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")]
    private static partial nint DefWindowProc(nint window, uint message, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct ScreenBounds(int Left, int Top, int Right, int Bottom);

    [InlineArray(6)]
    private struct ElementStates
    {
        private uint _first;
    }

    [InlineArray(6)]
    private struct ElementRectangles
    {
        private ScreenBounds _first;
    }

    /// <summary>The TITLEBARINFOEX of Windows.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct TitleBarInfo
    {
        public uint Size;
        public ScreenBounds TitleBar;
        public ElementStates States;
        public ElementRectangles ElementBounds;
    }
}
