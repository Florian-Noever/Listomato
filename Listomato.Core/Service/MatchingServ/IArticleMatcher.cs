using Listomato.Core.Data.Matching;

namespace Listomato.Core.Service.MatchingServ;

public interface IArticleMatcher
{
    /// <summary>Finds the article an entry means, such as the tomato for "2 reife Kirschtomaten"; null when no word is close enough.</summary>
    ArticleMatch? Match(string text);
}
