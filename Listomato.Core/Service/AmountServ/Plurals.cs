using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Chooses the form of a word after a number.</summary>
internal static class Plurals
{
    public static PluralForm GetForm(PluralRule rule, decimal number)
    {
        var isWhole = decimal.IsInteger(number);
        var lastDigit = number % 10;
        var lastTwoDigits = number % 100;
        return rule switch
        {
            PluralRule.BelowTwo when number < 2 => PluralForm.One,
            PluralRule.EastSlavic when lastDigit == 1 && lastTwoDigits != 11 => PluralForm.One,
            PluralRule.BelowTwo or PluralRule.EastSlavic when !isWhole => PluralForm.Other,
            PluralRule.BelowTwo => PluralForm.Other,
            PluralRule.EastSlavic => IsFew(lastDigit, lastTwoDigits) ? PluralForm.Few : PluralForm.Many,
            _ when number == 1 => PluralForm.One,
            PluralRule.Polish when isWhole => IsFew(lastDigit, lastTwoDigits) ? PluralForm.Few : PluralForm.Many,
            PluralRule.Czech when isWhole => number is >= 2 and <= 4 ? PluralForm.Few : PluralForm.Many,
            PluralRule.Romanian when !isWhole || lastTwoDigits is >= 1 and <= 19 => PluralForm.Few,
            PluralRule.Arabic when lastTwoDigits is >= 3 and <= 10 => PluralForm.Few,
            _ => PluralForm.Other,
        };
    }

    private static bool IsFew(decimal lastDigit, decimal lastTwoDigits) => lastDigit is >= 2 and <= 4 && lastTwoDigits is < 12 or > 14;
}
