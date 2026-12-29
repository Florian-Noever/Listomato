namespace Listomato.Core.Data.Review;

/// <summary>What a year of shopping was like.</summary>
public sealed record YearReview
{
    public required int Year { get; init; }

    /// <summary>How many items were ticked off.</summary>
    public required int ItemCount { get; init; }

    /// <summary>How many different things were bought.</summary>
    public required int DifferentCount { get; init; }

    /// <summary>How often fruit and vegetables were bought.</summary>
    public required int ProduceCount { get; init; }

    public required int TripCount { get; init; }

    /// <summary>The most weeks in a row that had a trip.</summary>
    public required int WeeksInARow { get; init; }

    /// <summary>The day of the week and the hour most trips started; null in a year without any.</summary>
    public required DayOfWeek? UsualDay { get; init; }

    public required TimeOnly? UsualTime { get; init; }

    /// <summary>What was bought most often, in that order.</summary>
    public required IReadOnlyList<Favorite> Favorites { get; init; }

    public required IReadOnlyList<AchievementProgress> Achievements { get; init; }

    public int ItemsPerTrip => TripCount == 0 ? 0 : (int)Math.Round((double)ItemCount / TripCount, MidpointRounding.AwayFromZero);

    public int ReachedCount => Achievements.Count(progress => progress.IsReached);
}
