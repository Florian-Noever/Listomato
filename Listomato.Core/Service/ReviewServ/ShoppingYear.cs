using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.ReviewServ;

/// <summary>Everything that happened in a year, and what can be counted of it.</summary>
internal sealed record ShoppingYear(IReadOnlyList<ReviewedTrip> Trips, int SharingDays)
{
    private const int DaysPerWeek = 7;

    public IReadOnlyList<Purchase> Purchases { get; } = [.. Trips.SelectMany(trip => trip.Purchases)];

    public int Count(Department department) => Purchases.Count(purchase => purchase.Look.Department == department);

    public int Count(IReadOnlySet<string> articles) => Purchases.Count(purchase => articles.Contains(purchase.Key));

    public int CountKinds() => CountKinds(static _ => true);

    public int CountKinds(Department department) => CountKinds(purchase => purchase.Look.Department == department);

    public int CountKinds(IReadOnlySet<string> articles) => CountKinds(purchase => articles.Contains(purchase.Key));

    public int CountMonths() => Trips.Select(trip => trip.Start.Month).Distinct().Count();

    /// <summary>Counts the most weeks in a row that had a trip. They start on Monday, as the first day of the calendar was one.</summary>
    public int CountWeeksInARow()
    {
        var (longest, current, previous) = (0, 0, -1);
        foreach (var week in Trips.Select(trip => DateOnly.FromDateTime(trip.Start.DateTime).DayNumber / DaysPerWeek).Distinct().Order())
        {
            current = week == previous + 1 ? current + 1 : 1;
            longest = Math.Max(longest, current);
            previous = week;
        }

        return longest;
    }

    private int CountKinds(Func<Purchase, bool> isCounted) => Purchases.Where(isCounted).DistinctBy(purchase => purchase.Key).Count();
}
