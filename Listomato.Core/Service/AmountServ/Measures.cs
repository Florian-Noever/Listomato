namespace Listomato.Core.Service.AmountServ;

/// <summary>The units that measure a weight or a volume and are no container.</summary>
internal static class Measures
{
    private static readonly HashSet<string> _ids =
    [
        "g", "hg", "kg", "dag", "pfund", "catty", "oz", "lb", "ml", "cl", "dl", "l", "pint", "quart", "gallon", "cup", "tablespoon", "teaspoon",
    ];

    public static bool Contains(string unit) => _ids.Contains(unit);
}
