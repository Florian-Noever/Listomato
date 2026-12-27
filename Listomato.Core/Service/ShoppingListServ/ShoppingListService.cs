using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Matching;
using Listomato.Core.Repository.DocumentRepo;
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
    private readonly TimeProvider _timeProvider;

    public ShoppingListService(IDocumentRepository<ShoppingListFile> repository, IArticleMatcher matcher, IUnreadableDataService unreadable, TimeProvider timeProvider, ILogger<ShoppingListService> logger)
    {
        _matcher = matcher;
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

    public AddResult Add(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        if (Find(text) is { } listed)
        {
            SetChecked(listed.Id, isChecked: false);
            return new AddResult(Current.Items.First(item => item.Id == listed.Id), listed.IsChecked ? AddOutcome.Reopened : AddOutcome.AlreadyListed);
        }

        var now = _timeProvider.GetUtcNow();
        var item = new ShoppingItem { Id = Guid.CreateVersion7(now), Name = GetName(text), ChangedAt = now };
        Replace([.. Current.Items, item]);
        return new AddResult(item, AddOutcome.Added);
    }

    public bool IsOpen(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Find(text) is { IsChecked: false };
    }

    public void SetChecked(Guid itemId, bool isChecked) => Change(itemId, item => item with { IsChecked = isChecked });

    public void Rename(Guid itemId, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Change(itemId, item => item with { Name = GetName(name) });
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

    /// <summary>Finds the item an entry stands for, in whichever form its words are; what is still open comes first.</summary>
    private ShoppingItem? Find(string text)
    {
        var key = _matcher.GetKey(text);
        return Current.Items.Where(item => _matcher.GetKey(item.Name) == key).MinBy(item => item.IsChecked);
    }

    private string GetName(string text) => _matcher.Match(text) is { Kind: MatchKind.Spelling } match ? match.Word.Text : text.Trim();

    private IReadOnlyList<RemovedItem> Remove(Func<ShoppingItem, bool> isRemoved)
    {
        RemovedItem[] removed = [.. Current.Items.Select((item, index) => new RemovedItem(index, item)).Where(item => isRemoved(item.Item))];
        if (removed.Length > 0)
            Replace([.. Current.Items.Where(item => !isRemoved(item))]);
        return removed;
    }

    private void Change(Guid itemId, Func<ShoppingItem, ShoppingItem> change)
    {
        if (Current.Items.FirstOrDefault(item => item.Id == itemId) is not { } before || change(before) is var after && after == before)
            return;

        Replace([.. Current.Items.Select(item => item.Id == itemId ? after with { ChangedAt = _timeProvider.GetUtcNow() } : item)]);
    }

    private void Replace(IReadOnlyList<ShoppingItem> items)
    {
        _stored.Replace(_stored.Current with { Lists = [Current with { Items = items }] });
        Changed?.Invoke();
    }
}
