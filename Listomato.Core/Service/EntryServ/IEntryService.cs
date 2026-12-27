using Listomato.Core.Data.Lists;

namespace Listomato.Core.Service.EntryServ;

/// <summary>Brings what the user types and ticks off to the list, and learns from it.</summary>
public interface IEntryService
{
    /// <summary>Adds what was typed, such as "2 kg Kartofeln": the amount is taken off and a clear typing mistake corrected.</summary>
    EntryResult Add(string text);

    /// <summary>Takes back a correction, and never corrects this entry again.</summary>
    EntryResult KeepSpelling(EntryResult corrected);

    /// <summary>Ticks an item off, which counts as a purchase, or marks it as open again.</summary>
    void SetChecked(ShoppingItem item, bool isChecked);
}
