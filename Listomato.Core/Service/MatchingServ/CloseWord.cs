using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>A word of the catalogue that differs from another one by a few typing mistakes.</summary>
internal sealed record CloseWord(CatalogWord Word, int Mistakes);
