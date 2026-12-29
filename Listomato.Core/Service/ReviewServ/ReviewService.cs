using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.History;
using Listomato.Core.Data.Review;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.ReviewServ;

public sealed class ReviewService : IReviewService
{
    private const int FavoriteCount = 5;
    private const int MinTripsToFinish = 3;

    /// <summary>The first day of December on which the year is as good as over, and the last one of January on which it still matters.</summary>
    private const int LastDaysStart = 15;
    private const int AfterwardsEnd = 31;
    private const int December = 12;

    public IReadOnlyList<int> Years => [.. _history.Current.Trips.Select(trip => trip.Start.Year).Append(_timeProvider.GetLocalNow().Year).Distinct().OrderDescending()];

    public int? FinishedYear => GetYearToFinish() is { } year && _history.Current.Trips.Count(trip => trip.Start.Year == year) >= MinTripsToFinish ? year : null;

    private readonly IHistoryService _history;
    private readonly ILookService _looks;
    private readonly IArticleMatcher _matcher;
    private readonly TimeProvider _timeProvider;
    private readonly IReadOnlyList<Achievement> _achievements;
    private readonly Lazy<Dictionary<string, CatalogWord>> _words;

    public ReviewService(IHistoryService history, ICatalogRepository catalog, LanguagePack language, ILookService looks, IArticleMatcher matcher, TimeProvider timeProvider)
    {
        _history = history;
        _looks = looks;
        _matcher = matcher;
        _timeProvider = timeProvider;
        _achievements = catalog.LoadAchievements();
        _words = new Lazy<Dictionary<string, CatalogWord>>(() => language.Words.Where(word => word.Use == WordUse.Preferred).ToDictionary(word => word.Article.Id));
    }

    public YearReview Review(int year)
    {
        var history = _history.Current;
        var reviewed = new ShoppingYear(
            [.. history.Trips.Where(trip => trip.Start.Year == year).Select(CreateTrip)],
            history.SharingDays.Count(day => day.Year == year));

        return new YearReview
        {
            Year = year,
            ItemCount = reviewed.Purchases.Count,
            DifferentCount = reviewed.CountKinds(),
            ProduceCount = reviewed.Count(Department.Produce),
            TripCount = reviewed.Trips.Count,
            WeeksInARow = reviewed.CountWeeksInARow(),
            UsualDay = FindMostFrequent(reviewed.Trips.Select(trip => trip.Start.DayOfWeek)),
            UsualTime = FindMostFrequent(reviewed.Trips.Select(trip => new TimeOnly(trip.Start.Hour, 0))),
            Favorites = [.. FindFavorites(reviewed.Purchases)],
            Achievements = [.. _achievements.Select(achievement => new AchievementProgress(achievement, AchievementCounters.Count(achievement.Id, reviewed)))],
        };
    }

    private int? GetYearToFinish() => _timeProvider.GetLocalNow() switch
    {
        { Month: December, Day: >= LastDaysStart } now => now.Year,
        { Month: 1, Day: <= AfterwardsEnd } now => now.Year - 1,
        _ => null,
    };

    private ReviewedTrip CreateTrip(ShoppingTrip trip) => new(trip.Start, [.. trip.Articles.Select(CreatePurchase), .. trip.Others.Select(CreateOtherPurchase)]);

    private Purchase CreatePurchase(string articleId)
        => _words.Value.GetValueOrDefault(articleId) is { } word ? new Purchase(articleId, word.Text, new ItemLook(word.Article.Icon, word.Article.Department)) : CreateOtherPurchase(articleId);

    private Purchase CreateOtherPurchase(string name) => new(_matcher.GetKey(name), name, _looks.GetLook(name));

    private static IEnumerable<Favorite> FindFavorites(IEnumerable<Purchase> purchases)
        => purchases
            .GroupBy(purchase => purchase.Key)
            .OrderByDescending(group => group.Count())
            .Take(FavoriteCount)
            .Select(group => new Favorite(group.Last().Name, group.Last().Look.Icon, group.Count()));

    private static T? FindMostFrequent<T>(IEnumerable<T> values) where T : struct
        => values.CountBy(value => value).Select(entry => ((T Value, int Count)?)(entry.Key, entry.Value)).MaxBy(entry => entry?.Count)?.Value;
}
