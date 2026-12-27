using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Data.Lists;

/// <summary>An entry that a tap adds.</summary>
/// <param name="Name">What to buy.</param>
/// <param name="Text">The entry, together with the amount that was typed.</param>
/// <param name="Look">Its symbol and department.</param>
/// <param name="IsListed">Whether the list has it already, still to be bought.</param>
public sealed record EntrySuggestion(string Name, string Text, ItemLook Look, bool IsListed);
