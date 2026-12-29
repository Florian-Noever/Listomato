using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>Finds words by their spelling without accents. The accents that were typed decide where words differ in nothing else.</summary>
internal sealed class SpellingTable
{
    private readonly bool _distinguishesAccents;
    private readonly Dictionary<string, CatalogWord> _words = [];
    private readonly Dictionary<string, List<CatalogWord>> _alikes = [];

    public SpellingTable(bool distinguishesAccents)
    {
        _distinguishesAccents = distinguishesAccents;
    }

    public void Add(string folded, CatalogWord word)
    {
        if (_words.TryAdd(folded, word))
            return;
        if (!_alikes.TryGetValue(folded, out var alikes))
            _alikes[folded] = alikes = [_words[folded]];

        alikes.Add(word);
    }

    public bool Contains(string folded) => _words.ContainsKey(folded);

    /// <summary>Finds the word a cleaned text spells. In a language that distinguishes accents there is none when they are wrong.</summary>
    public CatalogWord? Find(string text) => FindBest(text) is ({ } word, var fit) && (fit > AccentFit.Wrong || !_distinguishesAccents) ? word : null;

    /// <summary>Finds the word a cleaned text spells apart from wrong accents, in a language that distinguishes them.</summary>
    public CatalogWord? FindWithWrongAccents(string text) => _distinguishesAccents && FindBest(text) is ({ } word, AccentFit.Wrong) ? word : null;

    private (CatalogWord? Word, AccentFit Fit) FindBest(string text)
    {
        var folded = TextFolding.Simplify(text);
        if (!_words.TryGetValue(folded, out var only))
            return (null, AccentFit.Wrong);
        if (!_alikes.TryGetValue(folded, out var alikes))
            return (only, _distinguishesAccents ? GetFit(text, only) : AccentFit.Same);

        return alikes
            .Select(word => (Word: word, Fit: GetFit(text, word)))
            .OrderByDescending(found => found.Fit)
            .ThenBy(found => found.Word.Use == WordUse.Rare)
            .ThenByDescending(found => found.Word.Article.Popularity)
            .First();
    }

    private static AccentFit GetFit(string text, CatalogWord word) => Accents.Compare(text, TextFolding.Clean(word.Text));
}
