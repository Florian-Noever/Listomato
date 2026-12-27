using System.Globalization;

using Listomato.Core.Data.Lists;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;
using Listomato.Service.NotificationServ;

namespace Listomato.Service.ItemRemovalServ;

public sealed class ItemRemovalService : IItemRemovalService
{
    private readonly IShoppingListService _lists;
    private readonly INotificationService _notifications;
    private readonly AppTexts _texts;

    public ItemRemovalService(IShoppingListService lists, INotificationService notifications, AppTexts texts)
    {
        _lists = lists;
        _notifications = notifications;
        _texts = texts;
    }

    public void Remove(Guid itemId) => OfferUndo(_lists.Remove(itemId));

    public void RemoveChecked() => OfferUndo(_lists.RemoveChecked());

    private void OfferUndo(IReadOnlyList<RemovedItem> removed)
    {
        if (removed.Count > 0)
            _notifications.Show(Describe(removed), _texts.Undo, () => _lists.Restore(removed));
    }

    private string Describe(IReadOnlyList<RemovedItem> removed)
        => removed is [var single]
            ? string.Format(CultureInfo.CurrentCulture, _texts.ItemRemoved, single.Item.Name)
            : string.Format(CultureInfo.CurrentCulture, _texts.ItemsRemoved, removed.Count);
}
