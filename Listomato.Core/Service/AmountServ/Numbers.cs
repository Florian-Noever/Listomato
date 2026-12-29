using System.Globalization;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Reads numbers that are written with the digits of any script, such as "٣" and "３".</summary>
internal static class Numbers
{
    private const string DecimalSeparators = ".,٫";

    public static bool IsSeparator(char character) => DecimalSeparators.Contains(character);

    public static decimal? Read(string text)
        => decimal.TryParse(string.Concat(text.Select(ToAscii)), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) && number > 0 ? number : null;

    private static char ToAscii(char character)
    {
        if (char.IsDigit(character))
            return (char)('0' + CharUnicodeInfo.GetDecimalDigitValue(character));

        return IsSeparator(character) ? '.' : character;
    }
}
