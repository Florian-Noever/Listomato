using Avalonia.Controls;

namespace Listomato.Views;

/// <summary>
/// The name of the open list and what can be done with it. Where the window draws its own title bar, the header is the title bar, and the
/// buttons of the window are as high as it is.
/// </summary>
public sealed partial class HeaderView : UserControl
{
    public HeaderView()
    {
        InitializeComponent();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (TopLevel.GetTopLevel(this) is Window { ExtendClientAreaToDecorationsHint: true } window)
            window.ExtendClientAreaTitleBarHeightHint = e.NewSize.Height;
    }
}
