using Listomato.Core.Data.Lists;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Reads and writes amounts in the language of the app.</summary>
public interface IAmountService
{
    /// <summary>Takes the amount off an entry, at its start as in "2 kg Kartoffeln" or at its end as in "Milch 3x".</summary>
    ParsedEntry Split(string entry);

    /// <summary>Takes the amount off the start of an entry that is still being typed, so that "2 kg kar" can be completed.</summary>
    ParsedEntry SplitUnfinished(string entry);

    /// <summary>Reads a text that is only an amount; null when it is empty.</summary>
    Amount? Parse(string text);

    string Format(Amount amount);

    /// <summary>The ids of the units people use where the language is spoken, the usual ones first.</summary>
    IReadOnlyList<string> Units { get; }

    /// <summary>Whether a unit can follow a text, as it can "2 × 500" but not "a few".</summary>
    bool EndsWithNumber(string text);

    /// <summary>What a unit is called behind a text, such as "Dosen" behind "2". Without a text it is a single one.</summary>
    string GetUnitName(string unit, string text);

    /// <summary>Takes the unit off an amount.</summary>
    AmountParts Separate(Amount amount);

    /// <summary>Puts an amount together from both parts. A unit within the text comes first, and one without a text stands for a single one.</summary>
    Amount? Combine(AmountParts parts);

    /// <summary>Adds two amounts, such as 500 g and 1 kg to 1.5 kg. Units that do not go together are listed one after the other.</summary>
    Amount Add(Amount first, Amount second);
}
