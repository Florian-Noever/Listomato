using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.ShoppingListServ;

namespace Listomato.ViewModels;

public sealed partial class ItemViewModel : ObservableObject
{
    public string Name { get; }
    public Department Department { get; }

    /// <summary>The symbol of the article; null when the entry was not recognized.</summary>
    public IImage? Icon { get; }

    [ObservableProperty]
    public partial bool IsChecked { get; set; }

    private readonly Guid _id;
    private readonly IShoppingListService _lists;

    public ItemViewModel(ShoppingItem item, Department department, IImage? icon, IShoppingListService lists)
    {
        _id = item.Id;
        _lists = lists;
        Name = item.Name;
        Department = department;
        Icon = icon;
        IsChecked = item.IsChecked;
    }

    partial void OnIsCheckedChanged(bool value) => _lists.SetChecked(_id, value);
}
