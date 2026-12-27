using Listomato.Core.Data.Matching;

namespace Listomato.Core.Service.MatchingServ;

public interface ISuggestionService
{
    /// <summary>
    /// Completes what was typed so far, also with a typing mistake: "to" to "Tomaten", "tmoa" as well. The best suggestion comes first,
    /// each article at most once. What the user buys often moves up, and own words are suggested, too.
    /// </summary>
    IReadOnlyList<Suggestion> Suggest(string text, int count);
}
