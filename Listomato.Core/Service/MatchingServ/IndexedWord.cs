using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>A word of the catalogue in the forms it is searched by.</summary>
/// <param name="Word">The word as the catalogue has it.</param>
/// <param name="Folded">Its folded spelling, or the one of a reading.</param>
/// <param name="Letters">The numbers its letters have in the alphabet.</param>
/// <param name="IsReading">Whether the spelling is a reading, which says the same in other letters.</param>
internal sealed record IndexedWord(CatalogWord Word, string Folded, byte[] Letters, bool IsReading);
