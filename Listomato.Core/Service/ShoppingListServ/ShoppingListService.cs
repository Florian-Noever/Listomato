using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Matching;
using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Repository.ShoppingListRepo;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.MatchingServ;

using Microsoft.Extensions.Logging;

namespace Listomato.Core.Service.ShoppingListServ;

public sealed class ShoppingListService : IShoppingListService
{
    public ShoppingList Current { get; private set; } = CreateEmptyList();

    public event Action? Changed;

    private readonly IShoppingListRepository _repository;
    private readonly IArticleMatcher _matcher;
    private readonly IUnreadableDataService _unreadable;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ShoppingListService> _logger;
    private readonly SaveQueue<IReadOnlyList<ShoppingList>> _saves;
    private bool _isLoaded;

    public ShoppingListService(IShoppingListRepository repository, IArticleMatcher matcher, IUnreadableDataService unreadable, TimeProvider timeProvider, ILogger<ShoppingListService> logger)
    {
        _repository = repository;
        _matcher = matcher;
        _unreadable = unreadable;
        _timeProvider = timeProvider;
        _logger = logger;
        _saves = new SaveQueue<IReadOnlyList<ShoppingList>>(lists => _repository.SaveAsync(lists), ex => _logger.LogError(ex, "The shopping list could not be stored"));
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var lists = await ReadAsync(cancellationToken);
            _isLoaded = true;
            if (lists.Count == 0)
                return;

            Current = lists[0];
            Changed?.Invoke();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "The shopping list could not be loaded; the app starts with an empty one and does not save it");
        }
    }

    public ShoppingItem Add(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var item = new ShoppingItem { Id = Guid.CreateVersion7(_timeProvider.GetUtcNow()), Name = GetName(text.Trim()), ChangedAt = _timeProvider.GetUtcNow() };
        Replace(Current with { Items = [.. Current.Items, item] });
        return item;
    }

    public void SetChecked(Guid itemId, bool isChecked)
    {
        if (!Current.Items.Any(item => item.Id == itemId && item.IsChecked != isChecked))
            return;

        Replace(Current with { Items = [.. Current.Items.Select(item => item.Id == itemId ? item with { IsChecked = isChecked, ChangedAt = _timeProvider.GetUtcNow() } : item)] });
    }

    public Task FlushAsync() => _saves.WhenSavedAsync();

    private static ShoppingList CreateEmptyList() => new() { Id = Guid.CreateVersion7() };

    private string GetName(string text) => _matcher.Match(text) is { Kind: MatchKind.Spelling } match ? match.Word.Text : text;

    private void Replace(ShoppingList list)
    {
        Current = list;
        if (_isLoaded)
            _saves.Enqueue([list]);
        Changed?.Invoke();
    }

    private async Task<IReadOnlyList<ShoppingList>> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _repository.LoadAsync(cancellationToken);
        }
        catch (UnreadableDataException ex)
        {
            await _unreadable.KeepAsync(ex, cancellationToken);
            return [];
        }
    }
}
