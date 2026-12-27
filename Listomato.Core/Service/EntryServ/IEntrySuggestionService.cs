using Listomato.Core.Data.Lists;

namespace Listomato.Core.Service.EntryServ;

public interface IEntrySuggestionService
{
    /// <summary>Completes what was typed so far, or suggests what the user usually buys while there is no text.</summary>
    IReadOnlyList<EntrySuggestion> Suggest(string typed);
}
