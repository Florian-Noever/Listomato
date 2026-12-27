using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.EntryServ;

namespace Listomato.ViewModels;

public sealed partial class ItemViewModel : ObservableObject
{
    private const string AmountSeparator = ", ";

    public ShoppingItem Item { get; }
    public string Name => Item.Name;
    public ItemLook Look { get; }

    /// <summary>The symbol of the item; null when it was not recognized.</summary>
    public IImage? Icon { get; }

    /// <summary>How much to buy, in the language of the app; null when the user did not say.</summary>
    public string? AmountText { get; }

    /// <summary>What a screen reader says.</summary>
    public string Description => AmountText is null ? Name : Name + AmountSeparator + AmountText;

    [ObservableProperty]
    public partial bool IsChecked { get; set; }

    private readonly IEntryService _entries;

    public ItemViewModel(ShoppingItem item, ItemLook look, IImage? icon, string? amountText, IEntryService entries)
    {
        _entries = entries;
        Item = item;
        Look = look;
        Icon = icon;
        AmountText = amountText;
        IsChecked = item.IsChecked;
    }

    partial void OnIsCheckedChanged(bool value) => _entries.SetChecked(Item, value);
}
