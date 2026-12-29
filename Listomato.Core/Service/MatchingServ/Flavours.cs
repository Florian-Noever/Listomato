using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>Tells food from its flavour where a text names several articles.</summary>
internal static class Flavours
{
    private static readonly HashSet<Department> _preparedFood =
        [Department.Bakery, Department.Meat, Department.Chilled, Department.Pantry, Department.Sweets, Department.Drinks, Department.Frozen];

    /// <summary>Finds the position of the word that names the article: the first one, unless that is a fruit or a vegetable next to other food, as in "framboos jam" and "薯片番茄味".</summary>
    public static int FindProduct(IReadOnlyList<CatalogWord> words)
    {
        ArgumentNullException.ThrowIfNull(words);

        var position = words.TakeWhile(word => word.Article.Department == Department.Produce).Count();
        return position < words.Count && _preparedFood.Contains(words[position].Article.Department) ? position : 0;
    }
}
