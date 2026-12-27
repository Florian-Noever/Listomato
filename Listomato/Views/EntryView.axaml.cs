using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Listomato.Views;

public sealed partial class EntryView : UserControl
{
    public EntryView()
    {
        InitializeComponent();
    }

    /// <summary>Lets the user type right away where this does not bring up an on-screen keyboard.</summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsBrowser())
            Dispatcher.UIThread.Post(() => Entry.Focus());
    }
}
