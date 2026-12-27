using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Matching;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.MatchingServ;

using Microsoft.Extensions.Logging;

namespace Listomato.Core.Service.ShoppingListServ;

public sealed class ShoppingListService : IShoppingListService
{
    public ShoppingList Current => _stored.Current.Lists[0];

    public event Action? Changed;

    private readonly StoredValue<ShoppingListFile> _stored;
    private readonly IArticleMatcher _matcher;
    private readonly IAmountService _amounts;
    private readonly TimeProvider _timeProvider;

    public ShoppingListService(IDocumentRepository<ShoppingListFile> repository, IArticleMatcher matcher, IAmountService amounts, IUnreadableDataService unreadable, TimeProvider timeProvider, ILogger<ShoppingListService> logger)
    {
        _matcher = matcher;
        _amounts = amounts;
        _timeProvider = timeProvider;
        _stored = new StoredValue<ShoppingListFile>(CreateEmptyFile(), repository, unreadable, logger);
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var before = _stored.Current;
        await _stored.LoadAsync(cancellationToken);
        if (_stored.Current.Lists.Count == 0)
            _stored.Replace(before);
        if (_stored.Current != before)
            Changed?.Invoke();
    }

    public AddResult Add(string name, Amount? amount = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (Find(name) is { } listed)
            return AddAgain(listed, amount);

        var now = _timeProvider.GetUtcNow();
        var item = new ShoppingItem { Id = Guid.CreateVersion7(now), Name = GetName(name), Amount = amount, ChangedAt = now };
        Replace([.. Current.Items, item]);
        return new AddResult(item, AddOutcome.Added, null);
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
        return Find(name) is { IsChecked: false };
    }

    public bool SetChecked(Guid itemId, bool isChecked) => Change(itemId, item => item with { IsChecked = isChecked });

    public void Edit(Guid itemId, string name, Amount? amount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Change(itemId, item => item with { Name = GetName(name), Amount = amount });
    }

    public IReadOnlyList<RemovedItem> Remove(Guid itemId) => Remove(item => item.Id == itemId);

    public IReadOnlyList<RemovedItem> RemoveChecked() => Remove(item => item.IsChecked);

    public void Restore(IReadOnlyList<RemovedItem> removed)
    {
        ArgumentNullException.ThrowIfNull(removed);
        if (removed.Count == 0)
            return;

        var items = Current.Items.ToList();
        foreach (var (index, item) in removed.OrderBy(item => item.Index))
            items.Insert(Math.Min(index, items.Count), item);
        Replace(items);
    }

    public Task FlushAsync() => _stored.FlushAsync();

    private static ShoppingListFile CreateEmptyFile() => new() { Lists = [new ShoppingList { Id = Guid.CreateVersion7() }] };

    private AddResult AddAgain(ShoppingItem listed, Amount? amount)
    {
        if (listed.IsChecked)
            return new AddResult(Change(listed, item => item with { IsChecked = false, Amount = amount }), AddOutcome.Reopened, listed);
        if (amount is null)
            return new AddResult(listed, AddOutcome.AlreadyListed, listed);

        return new AddResult(Change(listed, item => item with { Amount = item.Amount is null ? amount : _amounts.Add(item.Amount, amount) }), AddOutcome.AmountChanged, listed);
    }

    /// <summary>Finds the item an entry stands for, in whichever form its words are; what is still open comes first.</summary>
    private ShoppingItem? Find(string name)
    {
        var key = _matcher.GetKey(name);
        return Current.Items.Where(item => _matcher.GetKey(item.Name) == key).MinBy(item => item.IsChecked);
    }

    private string GetName(string name) => _matcher.Match(name) is { Kind: MatchKind.Spelling } match ? match.Word.Text : name.Trim();

    private IReadOnlyList<RemovedItem> Remove(Func<ShoppingItem, bool> isRemoved)
    {
        RemovedItem[] removed = [.. Current.Items.Select((item, index) => new RemovedItem(index, item)).Where(item => isRemoved(item.Item))];
        if (removed.Length > 0)
            Replace([.. Current.Items.Where(item => !isRemoved(item))]);
        return removed;
    }

    private ShoppingItem Change(ShoppingItem before, Func<ShoppingItem, ShoppingItem> change)
    {
        if (change(before) is var after && after == before)
            return before;

        after = after with { ChangedAt = _timeProvider.GetUtcNow() };
        Replace([.. Current.Items.Select(item => item.Id == before.Id ? after : item)]);
        return after;
    }

    private bool Change(Guid itemId, Func<ShoppingItem, ShoppingItem> change)
        => Current.Items.FirstOrDefault(item => item.Id == itemId) is { } before && Change(before, change) != before;

    private void Replace(IReadOnlyList<ShoppingItem> items)
    {
        _stored.Replace(_stored.Current with { Lists = [Current with { Items = items }] });
        Changed?.Invoke();
    }
}
