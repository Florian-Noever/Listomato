using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.ShareServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;
using Listomato.Service.ClipboardServ;
using Listomato.Service.NotificationServ;
using Listomato.Service.QrCodeServ;
using Listomato.Service.SendServ;
using Listomato.Service.SheetServ;

namespace Listomato.ViewModels;

/// <summary>Shares the open list as a link and as a QR code of it.</summary>
public sealed partial class SharingViewModel : SheetViewModel
{
    public AppTexts Texts { get; }
    public bool CanSend => _sender.IsSupported;

    [ObservableProperty]
    public partial string Link { get; private set; } = "";

    /// <summary>The dark parts of the QR code; null when the list is too long for one.</summary>
    [ObservableProperty]
    public partial Geometry? Code { get; private set; }

    private readonly IShoppingListService _lists;
    private readonly IListSharingService _sharing;
    private readonly IHistoryService _history;
    private readonly IQrCodeService _codes;
    private readonly IClipboardService _clipboard;
    private readonly ISendService _sender;
    private readonly INotificationService _notifications;
    private readonly ISheetService _sheets;

    public SharingViewModel(
        IShoppingListService lists,
        IListSharingService sharing,
        IHistoryService history,
        IQrCodeService codes,
        IClipboardService clipboard,
        ISendService sender,
        INotificationService notifications,
        ISheetService sheets,
        AppTexts texts)
    {
        _lists = lists;
        _sharing = sharing;
        _history = history;
        _codes = codes;
        _clipboard = clipboard;
        _sender = sender;
        _notifications = notifications;
        _sheets = sheets;
        Texts = texts;
    }

    public void Open()
    {
        Link = _sharing.CreateLink(_lists.Current);
        Code = _codes.Draw(Link);
        _sheets.Open(this);
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        await _clipboard.SetTextAsync(Link);
        _history.AddSharing();
        _sheets.Close();
        _notifications.Show(Texts.LinkCopied);
    }

    [RelayCommand]
    private async Task SendAsync()
    {
        await _sender.SendAsync(Texts.GetName(_lists.Current), Link);
        _history.AddSharing();
    }
}
