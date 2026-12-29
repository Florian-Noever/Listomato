namespace Listomato.Core.Data.Catalog;

/// <summary>A unit of amounts, such as "Dose". Forms the language does not have are left out.</summary>
public sealed record AmountUnit
{
    /// <summary>What the unit is called in every language, such as "can".</summary>
    public required string Id { get; init; }

    /// <summary>The unit after the number one.</summary>
    public required string One { get; init; }

    /// <summary>The unit after small numbers, such as 2 to 4 in Slavic languages.</summary>
    public string? Few { get; init; }

    /// <summary>The unit after larger numbers, such as 5 in Slavic languages.</summary>
    public string? Many { get; init; }

    /// <summary>The unit after all other numbers, which are fractions in Slavic languages; the same as after the number one when left out.</summary>
    public string? Other { get; init; }

    /// <summary>Other ways to write it, such as "pck".</summary>
    public IReadOnlyList<string> Also { get; init; } = [];

    /// <summary>Whether the unit stands in front of its number, as in "大さじ2".</summary>
    public bool PrecedesNumber { get; init; }

    /// <summary>Whether nobody measures with it where the language is spoken, such as gallons in German. It is only there for what others have written.</summary>
    public bool IsForeign { get; init; }

    /// <summary>Everything the unit can be called, its usual names first.</summary>
    public IEnumerable<string> Names => new[] { One, Few, Many, Other }.OfType<string>().Concat(Also);

    public string GetName(PluralForm form) => form switch
    {
        PluralForm.One => One,
        PluralForm.Few => Few ?? Other ?? One,
        PluralForm.Many => Many ?? Other ?? One,
        _ => Other ?? One,
    };
}
