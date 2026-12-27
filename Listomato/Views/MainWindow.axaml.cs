using Avalonia.Controls;

namespace Listomato.Views;

public sealed partial class MainWindow : Window
{
    public MainWindow(MainView view)
    {
        InitializeComponent();
        Content = view;
    }
}
