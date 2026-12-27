using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>A word of the catalogue in the forms it is compared in.</summary>
internal sealed record IndexedWord(CatalogWord Word, string Folded, byte[] Letters);
