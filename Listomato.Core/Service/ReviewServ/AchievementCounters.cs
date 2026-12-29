using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.ReviewServ;

/// <summary>Counts what each achievement of the catalogue is about.</summary>
internal static class AchievementCounters
{
    private const int MorningEnd = 9;
    private const int EveningStart = 20;
    private const int MaxQuickItems = 3;

    public static IReadOnlySet<string> Cheeses { get; } = new HashSet<string>
    {
        "cheese", "feta", "mozzarella", "parmesan", "cream-cheese", "gouda", "emmental", "mountain-cheese", "brown-cheese", "grated-cheese", "sliced-cheese",
        "cheddar", "camembert", "goat-cheese", "blue-cheese", "halloumi", "paneer", "ricotta", "mascarpone", "cottage-cheese", "burrata", "raclette",
    };

    public static IReadOnlySet<string> CoffeeAndTea { get; } = new HashSet<string>
    {
        "coffee", "coffee-pads", "espresso", "coffee-beans", "ground-coffee", "instant-coffee", "iced-coffee",
        "tea", "green-tea", "black-tea", "herbal-tea", "barley-tea", "fruit-tea", "peppermint-tea", "chamomile-tea", "mate",
    };

    public static IReadOnlySet<string> BakingIngredients { get; } = new HashSet<string>
    {
        "flour", "wholemeal-flour", "spelt-flour", "sugar", "brown-sugar", "icing-sugar", "vanilla-sugar", "vanilla", "yeast", "baking-powder", "baking-soda",
        "corn-starch", "gelatin", "baking-chocolate", "chocolate-chips", "cocoa-powder", "sprinkles", "marzipan", "desiccated-coconut", "ground-almonds",
        "ground-hazelnuts", "cake-mix",
    };

    private static readonly Dictionary<string, Func<ShoppingYear, int>> _counters = new()
    {
        ["first-trip"] = static year => year.Trips.Count,
        ["hundred-items"] = static year => year.Purchases.Count,
        ["thousand-items"] = static year => year.Purchases.Count,
        ["weeks-in-a-row"] = static year => year.CountWeeksInARow(),
        ["every-month"] = static year => year.CountMonths(),
        ["big-shop"] = static year => year.Trips.Select(trip => trip.Purchases.Count).DefaultIfEmpty().Max(),
        ["quick-shop"] = static year => year.Trips.Count(trip => trip.Purchases.Count <= MaxQuickItems),
        ["many-departments"] = static year => year.Trips.Select(trip => trip.Purchases.DistinctBy(purchase => purchase.Look.Department).Count()).DefaultIfEmpty().Max(),
        ["early-bird"] = static year => year.Trips.Count(trip => trip.Start.Hour < MorningEnd),
        ["night-owl"] = static year => year.Trips.Count(trip => trip.Start.Hour >= EveningStart),
        ["explorer"] = static year => year.CountKinds(),
        ["loyal"] = static year => year.Purchases.CountBy(purchase => purchase.Key).Select(purchases => purchases.Value).DefaultIfEmpty().Max(),
        ["green-thumb"] = static year => year.CountKinds(Department.Produce),
        ["vitamins"] = static year => year.Count(Department.Produce),
        ["sweet-tooth"] = static year => year.Count(Department.Sweets),
        ["cheese-board"] = static year => year.CountKinds(Cheeses),
        ["wide-awake"] = static year => year.Count(CoffeeAndTea),
        ["baker"] = static year => year.Count(BakingIngredients),
        ["sparkling-clean"] = static year => year.Count(Department.Household),
        ["teamwork"] = static year => year.SharingDays,
    };

    public static IEnumerable<string> Ids => _counters.Keys;

    public static int Count(string achievementId, ShoppingYear year) => _counters[achievementId](year);
}
