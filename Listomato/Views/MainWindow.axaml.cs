using Avalonia;
using Avalonia.Controls;

using Listomato.Views.Interop;

namespace Listomato.Views;

/// <summary>
/// The window of the desktop app. On Windows the header of the app takes the place of the title bar: the window draws its buttons over the
/// right end of the header, and the free space of the header moves the window.
/// </summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Set while the content reaches into the title bar, so that styles can leave room for what the window draws there.</summary>
    public const string TitleBarClass = "title-bar";

    /// <summary>How much of the screen the window may take, so that it fits on small ones, too.</summary>
    private const double MaxScreenShare = 0.9;

    private IDisposable? _captionButtons;

    public MainWindow()
    {
        InitializeComponent();
        ExtendClientAreaToDecorationsHint = OperatingSystem.IsWindows();
        if ((Screens.Primary ?? Screens.All.FirstOrDefault()) is { } screen)
            Height = Math.Min(Height, screen.WorkingArea.Height / screen.Scaling * MaxScreenShare);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (OperatingSystem.IsWindows())
            _captionButtons = new CaptionButtonInterop(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        _captionButtons?.Dispose();
        base.OnClosed(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsExtendedIntoWindowDecorationsProperty)
            Classes.Set(TitleBarClass, IsExtendedIntoWindowDecorations);
    }
}
