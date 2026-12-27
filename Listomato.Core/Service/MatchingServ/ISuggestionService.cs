using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

public interface ISuggestionService
{
    /// <summary>Completes what was typed so far, also with a typing mistake: "to" to "Tomaten", "tmoa" as well. The best suggestion comes first, each article at most once.</summary>
    IReadOnlyList<CatalogWord> Suggest(string text, int count);
}
