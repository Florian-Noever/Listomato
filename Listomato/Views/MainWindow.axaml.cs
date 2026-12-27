using Avalonia.Controls;

namespace Listomato.Views;

public sealed partial class MainWindow : Window
{
    /// <summary>How much of the screen the window may take, so that its title bar fits on small ones, too.</summary>
    private const double MaxScreenShare = 0.9;

    public MainWindow()
    {
        InitializeComponent();
        if ((Screens.Primary ?? Screens.All.FirstOrDefault()) is { } screen)
            Height = Math.Min(Height, screen.WorkingArea.Height / screen.Scaling * MaxScreenShare);
    }
}
