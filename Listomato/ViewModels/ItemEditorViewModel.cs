using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;
using Listomato.Service.ItemRemovalServ;

namespace Listomato.ViewModels;

/// <summary>Changes or deletes one item of the list.</summary>
public sealed partial class ItemEditorViewModel : ObservableObject
{
    public AppTexts Texts { get; }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Name { get; set; } = "";

    private readonly IShoppingListService _lists;
    private readonly IItemRemovalService _removal;
    private Guid _itemId;

    public ItemEditorViewModel(IShoppingListService lists, IItemRemovalService removal, AppTexts texts)
    {
        _lists = lists;
        _removal = removal;
        Texts = texts;
    }

    private bool CanSave => !string.IsNullOrWhiteSpace(Name);

    public void Open(ItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);

        _itemId = item.Id;
        Name = item.Name;
        IsOpen = true;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        _lists.Rename(_itemId, Name);
        IsOpen = false;
    }

    [RelayCommand]
    private void Delete()
    {
        IsOpen = false;
        _removal.Remove(_itemId);
    }
}
