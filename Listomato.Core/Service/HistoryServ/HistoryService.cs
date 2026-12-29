using Listomato.Core.Data.History;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.VocabularyServ;

using Microsoft.Extensions.Logging;

namespace Listomato.Core.Service.HistoryServ;

public sealed class HistoryService : IHistoryService
{
    /// <summary>After a pause this long, the next item belongs to another trip.</summary>
    private static readonly TimeSpan _pauseBetweenTrips = TimeSpan.FromHours(2);

    /// <summary>Whoever opens a done item later than this wants to buy it again.</summary>
    private static readonly TimeSpan _timeToCorrect = TimeSpan.FromMinutes(15);

    public PurchaseHistory Current => _stored.Current;

    private readonly StoredValue<PurchaseHistory> _stored;
    private readonly IArticleMatcher _matcher;
    private readonly IVocabularyService _vocabulary;
    private readonly TimeProvider _timeProvider;

    public HistoryService(
        IDocumentRepository<PurchaseHistory> repository,
        IArticleMatcher matcher,
        IVocabularyService vocabulary,
        IUnreadableDataService unreadable,
        TimeProvider timeProvider,
        ILogger<HistoryService> logger)
    {
        _matcher = matcher;
        _vocabulary = vocabulary;
        _timeProvider = timeProvider;
        _stored = new StoredValue<PurchaseHistory>(new PurchaseHistory(), repository, unreadable, logger);
    }

    public Task LoadAsync(CancellationToken cancellationToken = default) => _stored.LoadAsync(cancellationToken);

    public void AddPurchase(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var now = _timeProvider.GetLocalNow();
        var trip = Remove(GetCurrentTrip(now) ?? new ShoppingTrip { Start = now, End = now }, name);
        ReplaceCurrentTrip(now, FindArticle(name) is { } article
            ? trip with { End = now, Articles = [.. trip.Articles, article] }
            : trip with { End = now, Others = [.. trip.Others, name.Trim()] });
    }

    public void RemovePurchase(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var now = _timeProvider.GetLocalNow();
        if (GetCurrentTrip(now) is not { } trip || now - trip.End > _timeToCorrect)
            return;

        var others = Remove(trip, name);
        ReplaceCurrentTrip(now, others.Articles.Count + others.Others.Count > 0 ? others : null);
    }

    public void AddSharing()
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        if (!Current.SharingDays.Contains(today))
            _stored.Replace(Current with { SharingDays = [.. Current.SharingDays, today] });
    }

    public PurchaseHistory Clear()
    {
        var before = Current;
        _stored.Replace(new PurchaseHistory());
        return before;
    }

    public void Restore(PurchaseHistory history)
    {
        ArgumentNullException.ThrowIfNull(history);
        _stored.Replace(history);
    }

    public Task FlushAsync() => _stored.FlushAsync();

    private ShoppingTrip? GetCurrentTrip(DateTimeOffset now) => Current.Trips.LastOrDefault() is { } last && (now - last.End).Duration() < _pauseBetweenTrips ? last : null;

    private void ReplaceCurrentTrip(DateTimeOffset now, ShoppingTrip? trip)
    {
        var earlier = GetCurrentTrip(now) is null ? Current.Trips : Current.Trips.SkipLast(1);
        _stored.Replace(Current with { Trips = trip is null ? [.. earlier] : [.. earlier, trip] });
    }

    private ShoppingTrip Remove(ShoppingTrip trip, string name)
    {
        var (article, key) = (FindArticle(name), _matcher.GetKey(name));
        return trip with
        {
            Articles = [.. trip.Articles.Where(other => other != article)],
            Others = [.. trip.Others.Where(other => _matcher.GetKey(other) != key)],
        };
    }

    /// <summary>Finds the article of a name, unless the user has chosen another symbol for it: then "Birne" may be a light bulb instead of a pear.</summary>
    private string? FindArticle(string name) => _vocabulary.Find(name)?.Icon is null ? _matcher.Match(name)?.Word.Article.Id : null;
}
