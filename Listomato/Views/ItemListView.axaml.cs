using Avalonia.Controls;
using Avalonia.VisualTree;

using Listomato.Controls;
using Listomato.ViewModels;

namespace Listomato.Views;

public sealed partial class ItemListView : UserControl
{
    public ItemListView()
    {
        InitializeComponent();
    }

    public void ScrollTo(Guid itemId)
        => this.GetVisualDescendants().OfType<ItemRow>().FirstOrDefault(row => row.DataContext is ItemViewModel item && item.Item.Id == itemId)?.BringIntoView();
}
