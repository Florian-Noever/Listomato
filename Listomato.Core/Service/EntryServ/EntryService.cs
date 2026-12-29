using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Service.EntryServ;

public sealed class EntryService : IEntryService
{
    private readonly IShoppingListService _lists;
    private readonly IAmountService _amounts;
    private readonly ICorrectionService _corrections;
    private readonly IVocabularyService _vocabulary;
    private readonly IHistoryService _history;
    private readonly ISettingsService _settings;

    public EntryService(
        IShoppingListService lists,
        IAmountService amounts,
        ICorrectionService corrections,
        IVocabularyService vocabulary,
        IHistoryService history,
        ISettingsService settings)
    {
        _lists = lists;
        _amounts = amounts;
        _corrections = corrections;
        _vocabulary = vocabulary;
        _history = history;
        _settings = settings;
    }

    public EntryResult Add(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var typed = _amounts.Split(text);
        return _settings.Current.CorrectsMistakes && _corrections.Correct(typed.Name) is { } corrected
            ? new EntryResult(_lists.Add(corrected, typed.Amount), typed)
            : new EntryResult(_lists.Add(typed.Name, typed.Amount), null);
    }

    public EntryResult KeepSpelling(EntryResult corrected)
    {
        ArgumentNullException.ThrowIfNull(corrected);
        if (corrected.Typed is not { } typed)
            return corrected;

        _vocabulary.Remember(typed.Name);
        _lists.Revert(corrected.Added);
        return new EntryResult(_lists.Add(typed.Name, typed.Amount), null);
    }

    public void SetChecked(ShoppingItem item, bool isChecked)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!_lists.SetChecked(item.Id, isChecked))
            return;

        if (isChecked)
        {
            _vocabulary.CountPurchase(item.Name);
            _history.AddPurchase(item.Name);
        }
        else
        {
            _history.RemovePurchase(item.Name);
        }
    }
}
