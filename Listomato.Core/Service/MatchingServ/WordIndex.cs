using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>Finds the words of a language by their spelling, their stem or their start, also with typing mistakes. All texts are folded.</summary>
internal sealed class WordIndex
{
    private const int MaxMistakes = 2;
    private const int MinLettersForTwoMistakes = 8;
    private const int MinLettersForRareWord = 7;
    private const int MinLettersForWrongStart = 7;
    private const int MinLettersForWrongLetter = 5;
    private const int MinModifierLength = 3;
    private const int PopularityWeight = 2;
    private const int RareWordPopularity = 2;
    private const int MistakePenalty = 9;
    private const int SameFirstLetterBonus = 4;

    public LanguageRules Rules { get; }

    private readonly IStemmer _stemmer;
    private readonly Alphabet _alphabet;
    private readonly IndexedWord[] _words;
    private readonly Dictionary<string, CatalogWord> _bySpelling = [];
    private readonly Dictionary<string, CatalogWord> _byStem = [];
    private readonly Dictionary<string, CatalogWord> _byMisspelling;
    private readonly HashSet<string> _otherWords;
    private readonly WordPart[] _parts;

    public WordIndex(LanguagePack language)
    {
        ArgumentNullException.ThrowIfNull(language);

        Rules = language.Rules;
        _stemmer = new SnowballStemmer(language.Rules.Stemmer);

        var folded = language.Words.Select(word => (Word: word, Text: TextFolding.Fold(word.Text))).ToArray();
        _alphabet = new Alphabet(folded.Select(word => word.Text));
        _words = [.. folded.Select(word => new IndexedWord(word.Word, word.Text, _alphabet.Encode(word.Text)))];
        foreach (var word in _words)
        {
            _bySpelling.TryAdd(word.Folded, word.Word);
            _byStem.TryAdd(StemAll(word.Folded), word.Word);
        }

        _byMisspelling = language.Misspellings.ToDictionary(entry => TextFolding.Fold(entry.Key), entry => _bySpelling[TextFolding.Fold(entry.Value)]);
        _otherWords = [.. language.OtherWords.Select(TextFolding.Fold)];
        _parts = [.. _words.SelectMany(GetParts), .. _byMisspelling.Select(entry => new WordPart(entry.Key, entry.Value, IsWhole: true, Mistakes: 1))];
        Array.Sort(_parts, static (left, right) => string.CompareOrdinal(left.Text, right.Text));
    }

    public CatalogWord? FindSpelling(string text) => _bySpelling.GetValueOrDefault(text);

    /// <summary>Finds the word that a common misspelling stands for.</summary>
    public CatalogWord? FindMisspelling(string text) => _byMisspelling.GetValueOrDefault(text);

    /// <summary>Finds a word by its stem; in a phrase the order of its words does not matter.</summary>
    public CatalogWord? FindStem(string text) => _otherWords.Contains(text) ? null : _byStem.GetValueOrDefault(StemAll(text));

    /// <summary>Reduces every word of the text to its stem and puts them in a fixed order.</summary>
    public string StemAll(string text)
        => text.Contains(' ') ? string.Join(' ', text.Split(' ').Select(_stemmer.Stem).Order(StringComparer.Ordinal)) : _stemmer.Stem(text);

    /// <summary>Whether the text is a word that others can follow in a compound, such as "tomaten" and "erdbeer".</summary>
    public bool IsModifier(string text)
        => text.Length >= MinModifierLength
            && (FindParts(text).Any(part => Rules.CompoundLinks.Contains(part.Text[text.Length..]))
                || Rules.CompoundLinks.Any(link => text.EndsWith(link, StringComparison.Ordinal) && _bySpelling.ContainsKey(text[..^link.Length])));

    /// <summary>Writes the text with the letters its other spellings stand for; null when it holds none of them.</summary>
    public string? Respell(string text)
    {
        var respelled = Rules.Spellings.Aggregate(text, static (current, spelling) => current.Replace(spelling.Key, spelling.Value, StringComparison.Ordinal));
        return respelled == text ? null : respelled;
    }

    public IEnumerable<WordStart> FindStarts(string text)
        => FindParts(text).Select(part => new WordStart(part.Word, part.Text.Length - text.Length, part.IsWhole, part.Mistakes));

    /// <summary>Finds words whose start differs from the text by typing mistakes: one in short texts, two in long ones.</summary>
    public IEnumerable<WordStart> FindStartsWithMistakes(string text)
    {
        if (text.Length > TypoCounter.MaxLength)
            yield break;

        var letters = _alphabet.Encode(text);
        var counter = new TypoCounter(letters);
        foreach (var word in _words)
        {
            var limit = GetMistakeLimit(text, word.Word);
            if (limit == 0)
                continue;

            var mistakes = counter.CountToStartOf(word.Letters, limit);
            if (mistakes > 0 && mistakes <= limit)
                yield return new WordStart(word.Word, Math.Max(0, word.Folded.Length - text.Length), Mistakes: mistakes, HasSameFirstLetter: word.Letters[0] == letters[0]);
        }
    }

    /// <summary>Finds the word that differs least from the text, and of several the most popular one.</summary>
    public CloseWord? FindClosest(string text) => FindClose(text, MaxMistakes).FirstOrDefault();

    /// <summary>
    /// Finds the usual word that differs from the text by a single typing mistake, unless this is true for words of several articles.
    /// A rare word is less likely what was meant than a word the catalogue does not know.
    /// </summary>
    public CatalogWord? FindOnlyMeant(string text)
    {
        var close = FindClose(text, maxMistakes: 1).Select(found => found.Word).ToArray();
        return close.DistinctBy(word => word.Article.Id).Count() == 1 && close[0].Use != WordUse.Rare ? close[0] : null;
    }

    private IEnumerable<CloseWord> FindClose(string text, int maxMistakes)
    {
        if (text.Length > TypoCounter.MaxLength || _otherWords.Contains(text))
            return [];

        var letters = _alphabet.Encode(text);
        var counter = new TypoCounter(letters);
        return _words
            .Select(word => (Word: word, Limit: Math.Min(maxMistakes, GetMistakeLimit(text, word.Word))))
            .Where(candidate => candidate.Limit > 0 && Math.Abs(candidate.Word.Letters.Length - letters.Length) <= candidate.Limit && IsLikelyMeant(text, candidate.Word.Folded))
            .Select(candidate => (candidate.Word, candidate.Limit, Mistakes: counter.CountTo(candidate.Word.Letters, candidate.Limit)))
            .Where(found => found.Mistakes <= found.Limit)
            .OrderByDescending(found => GetScore(found.Word, found.Mistakes, letters[0]))
            .Select(found => new CloseWord(found.Word.Word, found.Mistakes));
    }

    /// <summary>How many typing mistakes a text can have and still mean the word. For a rare word it has to be long: "kleine" is no "Kleie".</summary>
    private static int GetMistakeLimit(string text, CatalogWord word)
    {
        if (word.Use == WordUse.Rare)
            return text.Length < MinLettersForRareWord ? 0 : 1;

        return text.Length < MinLettersForTwoMistakes ? 1 : MaxMistakes;
    }

    private static int GetScore(IndexedWord word, int mistakes, byte firstLetter)
        => (word.Word.Use == WordUse.Rare ? RareWordPopularity : word.Word.Article.Popularity) * PopularityWeight - mistakes * MistakePenalty + (word.Letters[0] == firstLetter ? SameFirstLetterBonus : 0);

    /// <summary>Whether a short text can be the mistyped word at all: "Vase" is no "Käse", and "Heft" is no "Hefe".</summary>
    private static bool IsLikelyMeant(string text, string word)
        => text.Length >= MinLettersForWrongStart
            || (StartAlike(text, word) && (text.Length >= MinLettersForWrongLetter || text.Length != word.Length || HaveSameLetters(text, word)));

    private static bool StartAlike(string text, string word) => text[0] == word[0] || text.AsSpan(0, 2).SequenceEqual([word[1], word[0]]);

    private static bool HaveSameLetters(string text, string word) => text.Order().SequenceEqual(word.Order());

    private static IEnumerable<WordPart> GetParts(IndexedWord word)
    {
        yield return new WordPart(word.Folded, word.Word, IsWhole: true);
        for (var space = word.Folded.IndexOf(' '); space >= 0; space = word.Folded.IndexOf(' ', space + 1))
            yield return new WordPart(word.Folded[(space + 1)..], word.Word, IsWhole: false);
    }

    private IEnumerable<WordPart> FindParts(string start)
    {
        for (var i = FindFirstPart(start); i < _parts.Length && _parts[i].Text.StartsWith(start, StringComparison.Ordinal); i++)
            yield return _parts[i];
    }

    private int FindFirstPart(string start)
    {
        var low = 0;
        var high = _parts.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (string.CompareOrdinal(_parts[middle].Text, start) < 0)
                low = middle + 1;
            else
                high = middle;
        }

        return low;
    }
}
