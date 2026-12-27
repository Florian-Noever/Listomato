using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Service.EntryServ;

public sealed class EntrySuggestionService : IEntrySuggestionService
{
    private const int CompletionCount = 6;
    private const int HabitCount = 10;

    private readonly ISuggestionService _completions;
    private readonly IVocabularyService _vocabulary;
    private readonly IShoppingListService _lists;
    private readonly IAmountService _amounts;
    private readonly ILookService _looks;

    public EntrySuggestionService(ISuggestionService completions, IVocabularyService vocabulary, IShoppingListService lists, IAmountService amounts, ILookService looks)
    {
        _completions = completions;
        _vocabulary = vocabulary;
        _lists = lists;
        _amounts = amounts;
        _looks = looks;
    }

    public IReadOnlyList<EntrySuggestion> Suggest(string typed)
    {
        ArgumentNullException.ThrowIfNull(typed);
        return [.. string.IsNullOrWhiteSpace(typed) ? SuggestHabits() : Complete(typed)];
    }

    private IEnumerable<EntrySuggestion> SuggestHabits()
        => _vocabulary.GetHabits().Where(word => !_lists.IsOpen(word.Name)).Take(HabitCount).Select(word => Create(word.Name, null));

    private IEnumerable<EntrySuggestion> Complete(string typed)
    {
        var (name, amount) = _amounts.SplitUnfinished(typed);
        return _completions.Suggest(name, CompletionCount).Select(suggestion => Create(suggestion.Name, amount));
    }

    private EntrySuggestion Create(string name, Amount? amount)
        => new(name, amount is null ? name : $"{_amounts.Format(amount)} {name}", _looks.GetLook(name), _lists.IsOpen(name));
}
