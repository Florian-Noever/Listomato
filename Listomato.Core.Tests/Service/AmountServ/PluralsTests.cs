using Listomato.Core.Data.Catalog;
using Listomato.Core.Service.AmountServ;

namespace Listomato.Core.Tests.Service.AmountServ;

public sealed class PluralsTests
{
    [Theory]
    [InlineData(PluralRule.OneOrOther, "1", PluralForm.One)]
    [InlineData(PluralRule.OneOrOther, "0.5", PluralForm.Other)]
    [InlineData(PluralRule.OneOrOther, "21", PluralForm.Other)]
    [InlineData(PluralRule.BelowTwo, "0.5", PluralForm.One)]
    [InlineData(PluralRule.BelowTwo, "1.5", PluralForm.One)]
    [InlineData(PluralRule.BelowTwo, "2", PluralForm.Other)]
    [InlineData(PluralRule.EastSlavic, "1", PluralForm.One)]
    [InlineData(PluralRule.EastSlavic, "21", PluralForm.One)]
    [InlineData(PluralRule.EastSlavic, "3", PluralForm.Few)]
    [InlineData(PluralRule.EastSlavic, "5", PluralForm.Many)]
    [InlineData(PluralRule.EastSlavic, "11", PluralForm.Many)]
    [InlineData(PluralRule.EastSlavic, "13", PluralForm.Many)]
    [InlineData(PluralRule.EastSlavic, "1.5", PluralForm.Other)]
    [InlineData(PluralRule.Polish, "1", PluralForm.One)]
    [InlineData(PluralRule.Polish, "21", PluralForm.Many)]
    [InlineData(PluralRule.Polish, "22", PluralForm.Few)]
    [InlineData(PluralRule.Polish, "0.5", PluralForm.Other)]
    [InlineData(PluralRule.Czech, "4", PluralForm.Few)]
    [InlineData(PluralRule.Czech, "22", PluralForm.Many)]
    [InlineData(PluralRule.Czech, "2.5", PluralForm.Other)]
    [InlineData(PluralRule.Romanian, "1", PluralForm.One)]
    [InlineData(PluralRule.Romanian, "2", PluralForm.Few)]
    [InlineData(PluralRule.Romanian, "1.5", PluralForm.Few)]
    [InlineData(PluralRule.Romanian, "20", PluralForm.Other)]
    [InlineData(PluralRule.Romanian, "102", PluralForm.Few)]
    [InlineData(PluralRule.Arabic, "1", PluralForm.One)]
    [InlineData(PluralRule.Arabic, "2", PluralForm.Other)]
    [InlineData(PluralRule.Arabic, "10", PluralForm.Few)]
    [InlineData(PluralRule.Arabic, "11", PluralForm.Other)]
    public void GetForm_OfANumber_FollowsTheLanguage(PluralRule rule, string number, PluralForm expected)
        => Assert.Equal(expected, Plurals.GetForm(rule, decimal.Parse(number, System.Globalization.CultureInfo.InvariantCulture)));
}
