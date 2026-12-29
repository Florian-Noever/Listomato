using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>A word of the catalogue that differs from another one by a few typing mistakes.</summary>
/// <param name="Word">The word of the catalogue.</param>
/// <param name="Folded">Its spelling or its reading, whichever is close.</param>
/// <param name="IsReading">Whether it is a reading.</param>
/// <param name="Mistakes">How many mistakes make the difference.</param>
internal sealed record CloseWord(CatalogWord Word, string Folded, bool IsReading, int Mistakes);
