using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>Takes the prefix and the endings off a word that the language lists, the longest ones first, until there are none left.</summary>
internal sealed class AffixStemmer : IStemmer
{
    private readonly string[] _prefixes;
    private readonly (string Ending, string Replacement)[] _endings;
    private readonly int _shortestStem;

    public AffixStemmer(LanguageRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        _prefixes = [.. rules.Prefixes.OrderByDescending(prefix => prefix.Length)];
        _endings = [.. rules.Endings.SelectMany(group => group.Value.Select(ending => (Ending: ending, Replacement: group.Key))).OrderByDescending(entry => entry.Ending.Length)];
        _shortestStem = rules.ShortestStem;
    }

    public string Stem(string word)
    {
        var stem = word[GetPrefixLength(word)..];
        while (Shorten(stem) is { } shorter)
            stem = shorter;
        return stem;
    }

    private int GetPrefixLength(string word)
        => _prefixes.FirstOrDefault(prefix => word.Length - prefix.Length >= _shortestStem && word.StartsWith(prefix, StringComparison.Ordinal))?.Length ?? 0;

    /// <summary>Takes one ending off a word; null when it has none.</summary>
    private string? Shorten(string word)
    {
        foreach (var (ending, replacement) in _endings)
        {
            if (!word.EndsWith(ending, StringComparison.Ordinal) || word.Length - ending.Length + replacement.Length < _shortestStem)
                continue;

            return replacement.Length < ending.Length ? word[..^ending.Length] + replacement : null;
        }

        return null;
    }
}
