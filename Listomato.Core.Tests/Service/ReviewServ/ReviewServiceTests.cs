using System.Globalization;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.History;
using Listomato.Core.Data.Review;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.ReviewServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Tests.Service.ReviewServ;

public sealed class ReviewServiceTests
{
    private const int Year = 2027;

    private static readonly EmbeddedCatalogRepository _catalog = new();

    [Fact]
    public async Task Review_CountsWhatWasBoughtInThatYear()
    {
        var review = await ReviewAsync(
            CreateTrip(new DateTime(2026, 12, 31, 23, 50, 0), "milk", "egg"),
            CreateTrip(new DateTime(2027, 1, 2, 10, 15, 0), "milk", "tomato", "bread", "banana"),
            CreateTrip(new DateTime(2027, 1, 9, 10, 40, 0), "milk", "tomato", "Zaubertrank"),
            CreateTrip(new DateTime(2027, 1, 12, 17, 5, 0), "milk"),
            CreateTrip(new DateTime(2028, 1, 1, 0, 0, 0), "milk"));

        Assert.Equal((3, 8, 5, 3), (review.TripCount, review.ItemCount, review.DifferentCount, review.ProduceCount));
        Assert.Equal(3, review.ItemsPerTrip);
        Assert.Equal((DayOfWeek.Saturday, new TimeOnly(10, 0)), (review.UsualDay, review.UsualTime));
        Assert.Equal([new Favorite("Milch", "glass-of-milk", 3), new Favorite("Tomaten", "tomato", 2)], review.Favorites.Take(2));
    }

    [Fact]
    public async Task Review_AYearWithoutTrips_HasNothingToTell()
    {
        var review = await ReviewAsync();

        Assert.Equal((0, 0, 0), (review.TripCount, review.ItemCount, review.ItemsPerTrip));
        Assert.Null(review.UsualDay);
        Assert.Null(review.UsualTime);
        Assert.Empty(review.Favorites);
        Assert.All(review.Achievements, progress => Assert.Equal(0, progress.Count));
    }

    [Fact]
    public async Task Review_AfterAChangeOfTheLanguage_NamesTheArticlesInTheNewOne()
    {
        var core = await StartAsync("de", CreateTrip(new DateTime(2027, 3, 1), "milk", "Zaubertrank"));
        await core.FlushAsync();

        var english = await TestCore.StartAsync("en", core.Store, core.Clock);

        Assert.Equal(["Milk", "Zaubertrank"], english.Get<IReviewService>().Review(Year).Favorites.Select(favorite => favorite.Name));
    }

    [Fact]
    public async Task Review_OtherThings_AreCountedByTheirWordAndHaveTheSymbolOfTheUser()
    {
        var core = await StartAsync("de", CreateTrip(new DateTime(2027, 3, 1), "Zaubertrank"), CreateTrip(new DateTime(2027, 3, 8), "zaubertrank"));
        core.Get<IVocabularyService>().SetLook("Zaubertrank", "teapot", Department.Drinks);

        Assert.Equal([new Favorite("zaubertrank", "teapot", 2)], core.Get<IReviewService>().Review(Year).Favorites);
    }

    [Theory]
    [InlineData("2027-12-14", null)]
    [InlineData("2027-12-15", 2027)]
    [InlineData("2027-12-31", 2027)]
    [InlineData("2028-01-01", 2027)]
    [InlineData("2028-01-31", 2027)]
    [InlineData("2028-02-01", null)]
    public async Task FinishedYear_IsKnownAroundTheTurnOfTheYear(string today, int? expected)
    {
        var core = await StartAsync("de", [.. Enumerable.Range(1, 3).Select(month => CreateTrip(new DateTime(Year, month, 1), "milk"))]);

        core.Clock.Now = new DateTimeOffset(DateTime.Parse(today, CultureInfo.InvariantCulture), TimeSpan.Zero);

        Assert.Equal(expected, core.Get<IReviewService>().FinishedYear);
    }

    [Fact]
    public async Task FinishedYear_WithHardlyAnyTrips_IsNotWorthALookBack()
    {
        var core = await StartAsync("de", CreateTrip(new DateTime(Year, 5, 1), "milk"), CreateTrip(new DateTime(Year, 6, 1), "milk"));

        core.Clock.Now = new DateTimeOffset(Year, 12, 20, 12, 0, 0, TimeSpan.Zero);

        Assert.Null(core.Get<IReviewService>().FinishedYear);
    }

    [Fact]
    public async Task Years_AreThisOneAndThoseWithTrips()
    {
        var core = await StartAsync("de", CreateTrip(new DateTime(2024, 5, 1), "milk"), CreateTrip(new DateTime(2025, 5, 1), "milk"), CreateTrip(new DateTime(2025, 6, 1), "milk"));

        Assert.Equal([2026, 2025, 2024], core.Get<IReviewService>().Years);
    }

    [Fact]
    public void Achievements_AreCountedAndDifferent()
    {
        var achievements = _catalog.LoadAchievements();

        Assert.Equal(achievements.Select(achievement => achievement.Id).Order(), AchievementCounters.Ids.Order());
        Assert.Equal(achievements.Count, achievements.Select(achievement => achievement.Icon).Distinct().Count());
        Assert.All(achievements, achievement => Assert.True(achievement.Goal > 0));
    }

    [Fact]
    public void Achievements_KnowTheArticlesTheyCount()
    {
        string[] counted = [.. AchievementCounters.Cheeses, .. AchievementCounters.CoffeeAndTea, .. AchievementCounters.BakingIngredients];

        Assert.Empty(counted.Except(_catalog.Articles.Select(article => article.Id)));
    }

    public static TheoryData<string, ShoppingTrip[], int> Counts => new()
    {
        { "first-trip", Repeat(3, day => new DateTime(Year, 1, day), "milk"), 3 },
        { "hundred-items", Repeat(3, day => new DateTime(Year, 1, day), "milk", "bread"), 6 },
        { "thousand-items", Repeat(4, day => new DateTime(Year, 1, day), "milk", "bread"), 8 },
        { "weeks-in-a-row", [.. Repeat(5, week => new DateTime(Year, 1, 3).AddDays(7 * week), "milk"), .. Repeat(3, week => new DateTime(Year, 6, 6).AddDays(8 * week), "milk")], 5 },
        { "every-month", [.. Repeat(4, month => new DateTime(Year, month, 1), "milk"), .. Repeat(4, month => new DateTime(Year, month, 2), "milk")], 4 },
        { "big-shop", [CreateTrip(new DateTime(Year, 1, 1), "milk"), CreateTrip(new DateTime(Year, 1, 5), "milk", "bread", "Zaubertrank")], 3 },
        { "quick-shop", [CreateTrip(new DateTime(Year, 1, 1), "milk", "egg", "bread"), CreateTrip(new DateTime(Year, 1, 5), "milk", "egg", "bread", "tomato")], 1 },
        { "many-departments", [CreateTrip(new DateTime(Year, 1, 1), "milk", "egg", "bread", "tomato"), CreateTrip(new DateTime(Year, 1, 5), "milk")], 3 },
        { "early-bird", [CreateTrip(new DateTime(Year, 1, 1, 8, 59, 0), "milk"), CreateTrip(new DateTime(Year, 1, 5, 9, 0, 0), "milk")], 1 },
        { "night-owl", [CreateTrip(new DateTime(Year, 1, 1, 19, 59, 0), "milk"), CreateTrip(new DateTime(Year, 1, 5, 20, 0, 0), "milk")], 1 },
        { "explorer", Repeat(3, day => new DateTime(Year, 1, day), "milk", "Zaubertrank"), 2 },
        { "loyal", [.. Repeat(3, day => new DateTime(Year, 1, day), "milk", "egg"), CreateTrip(new DateTime(Year, 2, 1), "egg")], 4 },
        { "green-thumb", Repeat(3, day => new DateTime(Year, 1, day), "tomato", "banana", "milk"), 2 },
        { "vitamins", Repeat(3, day => new DateTime(Year, 1, day), "tomato", "banana", "milk"), 6 },
        { "sweet-tooth", Repeat(3, day => new DateTime(Year, 1, day), "chocolate", "milk"), 3 },
        { "cheese-board", Repeat(3, day => new DateTime(Year, 1, day), "gouda", "feta", "milk"), 2 },
        { "wide-awake", Repeat(3, day => new DateTime(Year, 1, day), "coffee", "tea", "milk"), 6 },
        { "baker", Repeat(3, day => new DateTime(Year, 1, day), "flour", "milk"), 3 },
        { "sparkling-clean", Repeat(3, day => new DateTime(Year, 1, day), "toilet-paper", "milk"), 3 },
    };

    [Theory]
    [MemberData(nameof(Counts), DisableDiscoveryEnumeration = true)]
    public async Task Achievements_CountWhatTheyAreAbout(string id, ShoppingTrip[] trips, int expected)
        => Assert.Equal(expected, (await ReviewAsync(trips)).Achievements.Single(progress => progress.Achievement.Id == id).Count);

    [Fact]
    public async Task Teamwork_CountsTheDaysOfTheYearOnWhichAListWasShared()
    {
        var core = await StartAsync("de");
        core.Get<IHistoryService>().Restore(new PurchaseHistory { SharingDays = [new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 1), new DateOnly(2027, 5, 1)] });

        Assert.Equal(2, core.Get<IReviewService>().Review(Year).Achievements.Single(progress => progress.Achievement.Id == "teamwork").Count);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public void IsReached_AtTheGoal(int count, bool expected) => Assert.Equal(expected, new AchievementProgress(new Achievement("teamwork", "handshake", 5), count).IsReached);

    private static async Task<YearReview> ReviewAsync(params ShoppingTrip[] trips) => (await StartAsync("de", trips)).Get<IReviewService>().Review(Year);

    private static async Task<TestCore> StartAsync(string language, params ShoppingTrip[] trips)
    {
        var core = await TestCore.StartAsync(language);
        core.Get<IHistoryService>().Restore(new PurchaseHistory { Trips = trips });
        return core;
    }

    private static ShoppingTrip[] Repeat(int count, Func<int, DateTime> getStart, params string[] things)
        => [.. Enumerable.Range(1, count).Select(number => CreateTrip(getStart(number), things))];

    private static ShoppingTrip CreateTrip(DateTime start, params string[] things)
    {
        var articles = _catalog.Articles.Select(article => article.Id).ToHashSet();
        var time = new DateTimeOffset(start, TimeSpan.Zero);
        return new ShoppingTrip { Start = time, End = time, Articles = [.. things.Where(articles.Contains)], Others = [.. things.Where(thing => !articles.Contains(thing))] };
    }
}
