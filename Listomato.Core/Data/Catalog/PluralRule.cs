namespace Listomato.Core.Data.Catalog;

/// <summary>The ways languages choose the form of a word after a number.</summary>
public enum PluralRule
{
    /// <summary>One form for 1 and another one for all other numbers.</summary>
    OneOrOther,

    /// <summary>One form for all numbers below 2, as in French.</summary>
    BelowTwo,

    /// <summary>1 and 21, 2 to 4 and 22 to 24, all other whole numbers, and fractions, as in Russian and Ukrainian.</summary>
    EastSlavic,

    /// <summary>1, 2 to 4 and 22 to 24, all other whole numbers, and fractions.</summary>
    Polish,

    /// <summary>1, 2 to 4, all other whole numbers, and fractions.</summary>
    Czech,

    /// <summary>1, up to 19 and fractions, and from 20 on.</summary>
    Romanian,

    /// <summary>1, 3 to 10, and all other numbers.</summary>
    Arabic,
}
