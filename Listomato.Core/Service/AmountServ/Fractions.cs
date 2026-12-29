using System.Globalization;
using System.Text.RegularExpressions;

namespace Listomato.Core.Service.AmountServ;

/// <summary>The fractions that have a sign of their own.</summary>
internal static partial class Fractions
{
    private static readonly (char Sign, int Numerator, int Denominator)[] _all = [('¼', 1, 4), ('½', 1, 2), ('¾', 3, 4)];

    public static bool IsSign(char character) => _all.Any(fraction => fraction.Sign == character);

    public static decimal? Find(string text) => text is [var sign] && IsSign(sign) ? GetValue(_all.First(fraction => fraction.Sign == sign)) : null;

    public static string? FindSign(decimal value) => _all.Where(fraction => GetValue(fraction) == value).Select(fraction => fraction.Sign.ToString()).FirstOrDefault();

    /// <summary>Puts the signs in place of fractions that are written with a slash, in the digits of any script.</summary>
    public static string WriteSigns(string text) => WrittenPattern.Replace(text, static match =>
    {
        var (numerator, denominator) = (GetDigit(match.Groups[1]), GetDigit(match.Groups[2]));
        return _all.Where(fraction => fraction.Numerator == numerator && fraction.Denominator == denominator).Select(fraction => fraction.Sign.ToString()).FirstOrDefault(match.Value);
    });

    private static decimal GetValue((char Sign, int Numerator, int Denominator) fraction) => (decimal)fraction.Numerator / fraction.Denominator;

    private static int GetDigit(Group digit) => CharUnicodeInfo.GetDecimalDigitValue(digit.Value[0]);

    [GeneratedRegex(@"(?<!\d)(\d)[/⁄／](\d)(?!\d)")]
    private static partial Regex WrittenPattern { get; }
}
