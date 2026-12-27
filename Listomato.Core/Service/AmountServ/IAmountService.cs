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

    /// <summary>Adds two amounts, such as 500 g and 1 kg to 1.5 kg. Units that do not go together are listed one after the other.</summary>
    Amount Add(Amount first, Amount second);
}
