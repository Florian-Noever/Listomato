namespace Listomato.Core.Service.AmountServ;

/// <summary>The fractions that have a sign of their own.</summary>
internal static class Fractions
{
    private static readonly (string Sign, string Written, decimal Value)[] _all = [("¼", "1/4", 0.25m), ("½", "1/2", 0.5m), ("¾", "3/4", 0.75m)];

    public static decimal? Find(string sign) => _all.FirstOrDefault(fraction => fraction.Sign == sign) is { Sign: not null } found ? found.Value : null;

    public static string? FindSign(decimal value) => _all.FirstOrDefault(fraction => fraction.Value == value).Sign;

    /// <summary>Puts the signs in place of fractions that are written with a slash.</summary>
    public static string WriteSigns(string text) => _all.Aggregate(text, static (current, fraction) => current.Replace(fraction.Written, fraction.Sign, StringComparison.Ordinal));
}
