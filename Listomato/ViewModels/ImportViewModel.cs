using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.ShareServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;
using Listomato.Service.IconServ;
using Listomato.Service.NotificationServ;
using Listomato.Service.SheetServ;

namespace Listomato.ViewModels;

/// <summary>Shows a list that someone has sent, and takes it over if the user wants to.</summary>
public sealed partial class ImportViewModel : ObservableObject
{
    public AppTexts Texts { get; }
    public string AddText => AppTexts.Fill(Texts.AddToList, Texts.GetName(_lists.Current));

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<ReceivedItem> Items { get; private set; } = [];

    private readonly IListSharingService _sharing;
    private readonly IShoppingListService _lists;
    private readonly IAmountService _amounts;
    private readonly ILookService _looks;
    private readonly IIconService _icons;
    private readonly INotificationService _notifications;
    private readonly ISheetService _sheets;
    private IReadOnlyList<ParsedEntry> _entries = [];

    public ImportViewModel(
        IListSharingService sharing,
        IShoppingListService lists,
        IAmountService amounts,
        ILookService looks,
        IIconService icons,
        INotificationService notifications,
        ISheetService sheets,
        AppTexts texts)
    {
        _sharing = sharing;
        _lists = lists;
        _amounts = amounts;
        _looks = looks;
        _icons = icons;
        _notifications = notifications;
        _sheets = sheets;
        Texts = texts;
    }

    /// <summary>Whether a text is more than a single entry.</summary>
    public bool IsList(string text) => _sharing.IsList(text);

    public void Open(string text)
    {
        try
        {
            if (_sharing.Read(text) is { } list)
                Show(list);
        }
        catch (ShareLinkException ex)
        {
            _notifications.Show(ex.IsFromNewerVersion ? Texts.LinkTooNew : Texts.LinkDamaged);
        }
    }

    [RelayCommand]
    private void AddToCurrent()
    {
        _lists.AddAll(_entries);
        _sheets.Close();
    }

    [RelayCommand]
    private void AddAsNew()
    {
        _lists.CreateList(Title);
        AddToCurrent();
    }

    private void Show(SharedList list)
    {
        _entries = list.Entries;
        Title = list.Name ?? Texts.SharedList;
        Items = [.. list.Entries.Select(entry => new ReceivedItem(entry.Name, entry.Amount is null ? null : _amounts.Format(entry.Amount), _icons.GetImage(_looks.GetLook(entry.Name).Icon)))];
        OnPropertyChanged(nameof(AddText));
        _sheets.Open(this);
    }
}
