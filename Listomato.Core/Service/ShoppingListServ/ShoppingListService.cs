using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Matching;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.TranslationServ;

using Microsoft.Extensions.Logging;

namespace Listomato.Core.Service.ShoppingListServ;

public sealed class ShoppingListService : IShoppingListService
{
    public IReadOnlyList<ShoppingList> Lists => _stored.Current.Lists;

    public ShoppingList Current => Lists.FirstOrDefault(list => list.Id == _stored.Current.CurrentListId) ?? Lists[0];

    public event Action? Changed;

    private readonly StoredValue<ShoppingListFile> _stored;
    private readonly IArticleMatcher _matcher;
    private readonly IAmountService _amounts;
    private readonly ITranslationService _translations;
    private readonly TimeProvider _timeProvider;

    public ShoppingListService(
        IDocumentRepository<ShoppingListFile> repository,
        IArticleMatcher matcher,
        IAmountService amounts,
        ITranslationService translations,
        IUnreadableDataService unreadable,
        TimeProvider timeProvider,
        ILogger<ShoppingListService> logger)
    {
        _matcher = matcher;
        _amounts = amounts;
        _translations = translations;
        _timeProvider = timeProvider;
        _stored = new StoredValue<ShoppingListFile>(translations.Translate(new ShoppingListFile { Lists = [CreateEmptyList(name: null)] }), repository, unreadable, logger);
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var before = _stored.Current;
        await _stored.LoadAsync(cancellationToken);
        if (_stored.Current.Lists.Count == 0)
            _stored.Replace(before);
        if (_translations.Translate(_stored.Current) is var translated && translated != _stored.Current)
            _stored.Replace(translated);
        if (_stored.Current != before)
            Changed?.Invoke();
    }

    public void OpenList(Guid listId)
    {
        if (listId != Current.Id && Lists.Any(list => list.Id == listId))
            Replace(_stored.Current with { CurrentListId = listId });
    }

    public void CreateList(string? name)
    {
        var list = CreateEmptyList(name);
        Replace(_stored.Current with { CurrentListId = list.Id, Lists = [.. Lists, list] });
    }

    public void RenameList(Guid listId, string? name)
    {
        if (Lists.FirstOrDefault(list => list.Id == listId) is { } list && list.Name != Normalize(name))
            Replace(list with { Name = Normalize(name) });
    }

    public RemovedList RemoveList(Guid listId)
    {
        if (Lists.Count == 1)
            throw new InvalidOperationException("The only list cannot be deleted.");

        var (index, list) = Lists.Index().First(entry => entry.Item.Id == listId);
        var removed = new RemovedList(index, list, WasOpen: list == Current);
        ShoppingList[] others = [.. Lists.Where(other => other != list)];
        Replace(_stored.Current with { CurrentListId = removed.WasOpen ? others[Math.Min(index, others.Length - 1)].Id : Current.Id, Lists = others });
        return removed;
    }

    public void RestoreList(RemovedList removed)
    {
        ArgumentNullException.ThrowIfNull(removed);

        var lists = Lists.ToList();
        lists.Insert(Math.Min(removed.Index, lists.Count), removed.List);
        Replace(_stored.Current with { CurrentListId = removed.WasOpen ? removed.List.Id : Current.Id, Lists = lists });
    }

    public AddResult Add(string name, Amount? amount = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var (list, result) = Add(Current, new ParsedEntry(name, amount));
        if (list != Current)
            Replace(list);
        return result;
    }

    public void AddAll(IEnumerable<ParsedEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var list = entries.Aggregate(Current, (current, entry) => Add(current, entry).List);
        if (list != Current)
            Replace(list);
    }

    public void Revert(AddResult added)
    {
        ArgumentNullException.ThrowIfNull(added);

        if (added.Before is { } before)
            Change(added.Item.Id, _ => before);
        else
            Remove(added.Item.Id);
    }

    public bool IsOpen(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Find(Current, name) is { IsChecked: false };
    }

    public bool SetChecked(Guid itemId, bool isChecked) => Change(itemId, item => item with { IsChecked = isChecked });

    public void Edit(Guid itemId, string name, Amount? amount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Change(itemId, item => item with { Name = GetName(name), Amount = amount });
    }

    public IReadOnlyList<RemovedItem> Remove(Guid itemId) => FindListOf(itemId) is { } list ? Remove(list, item => item.Id == itemId) : [];

    public IReadOnlyList<RemovedItem> RemoveChecked() => Remove(Current, item => item.IsChecked);

    public void Restore(IReadOnlyList<RemovedItem> removed)
    {
        ArgumentNullException.ThrowIfNull(removed);
        if (removed.Count == 0 || Lists.FirstOrDefault(list => list.Id == removed[0].ListId) is not { } list)
            return;

        var items = list.Items.ToList();
        foreach (var (_, index, item) in removed.OrderBy(item => item.Index))
            items.Insert(Math.Min(index, items.Count), item);
        Replace(list with { Items = items });
    }

    public Task FlushAsync() => _stored.FlushAsync();

    private static ShoppingList CreateEmptyList(string? name) => new() { Id = Guid.CreateVersion7(), Name = Normalize(name) };

    private static string? Normalize(string? name) => string.IsNullOrWhiteSpace(name) ? null : name.Trim();

    private (ShoppingList List, AddResult Result) Add(ShoppingList list, ParsedEntry entry)
    {
        if (Find(list, entry.Name) is not { } listed)
        {
            var now = _timeProvider.GetUtcNow();
            var item = new ShoppingItem { Id = Guid.CreateVersion7(now), Name = GetName(entry.Name), Amount = entry.Amount, ChangedAt = now };
            return (list with { Items = [.. list.Items, item] }, new AddResult(item, AddOutcome.Added, null));
        }

        var (changed, outcome) = AddAgain(listed, entry.Amount);
        if (changed == listed)
            return (list, new AddResult(listed, outcome, listed));

        changed = changed with { ChangedAt = _timeProvider.GetUtcNow() };
        return (Exchange(list, changed), new AddResult(changed, outcome, listed));
    }

    private (ShoppingItem Item, AddOutcome Outcome) AddAgain(ShoppingItem listed, Amount? amount) => listed switch
    {
        { IsChecked: true } => (listed with { IsChecked = false, Amount = amount }, AddOutcome.Reopened),
        _ when amount is null => (listed, AddOutcome.AlreadyListed),
        { Amount: null } => (listed with { Amount = amount }, AddOutcome.AmountChanged),
        _ => (listed with { Amount = _amounts.Add(listed.Amount, amount) }, AddOutcome.AmountChanged),
    };

    /// <summary>Finds the item an entry stands for, in whichever form its words are; what is still open comes first.</summary>
    private ShoppingItem? Find(ShoppingList list, string name)
    {
        var key = _matcher.GetKey(name);
        return list.Items.Where(item => _matcher.GetKey(item.Name) == key).MinBy(item => item.IsChecked);
    }

    private ShoppingList? FindListOf(Guid itemId) => Lists.FirstOrDefault(list => list.Items.Any(item => item.Id == itemId));

    private string GetName(string name) => _matcher.Match(name) is { Kind: MatchKind.Spelling } match ? match.Word.Text : name.Trim();

    private IReadOnlyList<RemovedItem> Remove(ShoppingList list, Func<ShoppingItem, bool> isRemoved)
    {
        RemovedItem[] removed = [.. list.Items.Index().Where(entry => isRemoved(entry.Item)).Select(entry => new RemovedItem(list.Id, entry.Index, entry.Item))];
        if (removed.Length > 0)
            Replace(list with { Items = [.. list.Items.Where(item => !isRemoved(item))] });
        return removed;
    }

    private bool Change(Guid itemId, Func<ShoppingItem, ShoppingItem> change)
    {
        if (FindListOf(itemId) is not { } list || list.Items.First(item => item.Id == itemId) is var before && change(before) is var after && after == before)
            return false;

        Replace(Exchange(list, after with { ChangedAt = _timeProvider.GetUtcNow() }));
        return true;
    }

    private static ShoppingList Exchange(ShoppingList list, ShoppingItem changed) => list with { Items = [.. list.Items.Select(item => item.Id == changed.Id ? changed : item)] };

    private void Replace(ShoppingList list) => Replace(_stored.Current with { Lists = [.. Lists.Select(other => other.Id == list.Id ? list : other)] });

    private void Replace(ShoppingListFile file)
    {
        _stored.Replace(file);
        Changed?.Invoke();
    }
}
