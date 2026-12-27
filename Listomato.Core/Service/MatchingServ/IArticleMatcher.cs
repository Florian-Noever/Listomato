using Listomato.Core.Data.Matching;

namespace Listomato.Core.Service.MatchingServ;

public interface IArticleMatcher
{
    /// <summary>Finds the article an entry means, such as the tomato for "2 reife Kirschtomaten"; null when no word is close enough.</summary>
    ArticleMatch? Match(string text);

    /// <summary>What entries that mean the same have in common, whatever form their words are in: "Tomate" and "tomaten" share a key, "Kirschtomaten" has another one.</summary>
    string GetKey(string text);
}
