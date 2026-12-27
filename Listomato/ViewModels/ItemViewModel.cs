using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.ShoppingListServ;

namespace Listomato.ViewModels;

public sealed partial class ItemViewModel : ObservableObject
{
    public Guid Id { get; }
    public string Name { get; }
    public ItemLook Look { get; }

    /// <summary>The symbol of the item; null when it was not recognized.</summary>
    public IImage? Icon { get; }

    [ObservableProperty]
    public partial bool IsChecked { get; set; }

    private readonly IShoppingListService _lists;

    public ItemViewModel(ShoppingItem item, ItemLook look, IImage? icon, IShoppingListService lists)
    {
        _lists = lists;
        Id = item.Id;
        Name = item.Name;
        Look = look;
        Icon = icon;
        IsChecked = item.IsChecked;
    }

    partial void OnIsCheckedChanged(bool value) => _lists.SetChecked(Id, value);
}
