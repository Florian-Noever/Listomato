using System.Globalization;

using Avalonia.Media;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Review;
using Listomato.Data;
using Listomato.Service.IconServ;

namespace Listomato.ViewModels;

/// <summary>Turns what is known about a year into what the user reads and sees.</summary>
public sealed class YearPresenter
{
    private const int CardAchievements = 6;
    private const string Times = "×";
    private const string ShortTimeFormat = "t";
    private const string AppIcon = "tomato";
    private const string TripsIcon = "shopping-cart";
    private const string TripSizeIcon = "basket";
    private const string DayIcon = "spiral-calendar";
    private const string TimeIcon = "alarm-clock";
    private const string ProduceIcon = "broccoli";

    /// <summary>What stands around the title until enough was bought.</summary>
    private static readonly string[] _openingIcons = ["tomato", "glass-of-milk", "bread", "cheese-wedge", "banana", "avocado", "egg", "hot-beverage"];

    private readonly IIconService _icons;
    private readonly AppTexts _texts;

    public YearPresenter(IIconService icons, AppTexts texts)
    {
        _icons = icons;
        _texts = texts;
    }

    public IReadOnlyList<StoryCard> CreateCards(YearReview review)
    {
        ArgumentNullException.ThrowIfNull(review);

        var year = Format(review.Year);
        return
        [
            new OpeningCard(_texts.ShoppingYear, year, _texts.ReviewIntro, [.. GetOpeningIcons(review).Select(_icons.GetImage)]),
            new NumbersCard(Format(review.ItemCount), _texts.ItemsBought, [.. DescribeHabits(review)]),
            new FavoritesCard(_texts.Favorites, [.. review.Favorites.Select((favorite, index) => new FavoriteRow(Format(index + 1), _icons.GetImage(favorite.Icon), favorite.Name, Format(favorite.Count) + Times))]),
            new AchievementsCard(_texts.Achievements, DescribeReached(review), [.. SortByEffort(review.Achievements).Take(CardAchievements).Select(Describe)]),
            new SummaryCard(_texts.MyShoppingYear, year, SumUp(review), [.. review.Favorites.Select(favorite => _icons.GetImage(favorite.Icon)).Where(icon => icon is not null)], _icons.GetImage(AppIcon)),
        ];
    }

    public IReadOnlyList<AchievementRow> DescribeAchievements(YearReview review)
    {
        ArgumentNullException.ThrowIfNull(review);

        return [.. review.Achievements.Select(Describe)];
    }

    /// <summary>Tells how many achievements were reached, such as "4/20".</summary>
    public string DescribeReached(YearReview review)
    {
        ArgumentNullException.ThrowIfNull(review);
        return DescribeShare(review.ReachedCount, review.Achievements.Count);
    }

    /// <summary>Writes a number without separators, as the web app does not know those of the language.</summary>
    public static string Format(int number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>Puts first what was only just reached, as it took the most, and then what is close to it.</summary>
    private static IEnumerable<AchievementProgress> SortByEffort(IEnumerable<AchievementProgress> achievements)
        => achievements.OrderByDescending(progress => progress.IsReached).ThenBy(progress => progress.IsReached ? progress.Share : -progress.Share);

    private AchievementRow Describe(AchievementProgress progress)
    {
        var (achievement, text) = (progress.Achievement, _texts.AchievementTexts[progress.Achievement.Id]);
        return new AchievementRow(_icons.GetImage(achievement.Icon), text.Name, text.Goal, progress.IsReached, Math.Min(1, progress.Share), DescribeShare(progress.Count, achievement.Goal));
    }

    private static string DescribeShare(int count, int goal) => $"{Format(count)}/{Format(goal)}";

    private static IEnumerable<string> GetOpeningIcons(YearReview review)
        => review.Favorites.Select(favorite => favorite.Icon).OfType<string>().Concat(_openingIcons).Distinct().Take(_openingIcons.Length);

    private IEnumerable<YearFact> DescribeHabits(YearReview review)
    {
        yield return CreateFact(TripsIcon, _texts.Trips, Format(review.TripCount));
        yield return CreateFact(TripSizeIcon, _texts.ItemsPerTrip, Format(review.ItemsPerTrip));
        if (review.UsualDay is { } day)
            yield return CreateFact(DayIcon, _texts.UsualDay, _texts.Weekdays[day]);
        if (review.UsualTime is { } time)
            yield return CreateFact(TimeIcon, _texts.UsualTime, time.ToString(ShortTimeFormat, CultureInfo.CurrentCulture));
        yield return CreateFact(ProduceIcon, _texts.Departments[Department.Produce], Format(review.ProduceCount));
    }

    private YearFact[] SumUp(YearReview review) =>
    [
        new(Icon: null, _texts.ItemsBought, Format(review.ItemCount)),
        new(Icon: null, _texts.Trips, Format(review.TripCount)),
        new(Icon: null, _texts.DifferentItems, Format(review.DifferentCount)),
        new(Icon: null, _texts.Achievements, Format(review.ReachedCount)),
    ];

    private YearFact CreateFact(string icon, string label, string value) => new(_icons.GetImage(icon), label, value);
}
