using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>
/// Finds the words of a language by their spelling, their stem or their start, also with typing mistakes. It takes cleaned texts and compares
/// them without accents, except in languages where accents make other words.
/// </summary>
internal sealed class WordIndex
{
    private const int MaxMistakes = 2;
    private const int MinLettersForMistake = 4;
    private const int MinLettersForTwoMistakes = 8;
    private const int MinLettersForRareWord = 7;
    private const int MinLettersForWrongStart = 7;
    private const int MinLettersForWrongLetter = 5;
    private const int MinModifierLength = 3;
    private const int MinKindLength = 3;
    private const int PopularityWeight = 2;
    private const int RareWordPopularity = 2;
    private const int MistakePenalty = 9;
    private const int SameFirstLetterBonus = 4;
    private const char KeySeparator = '#';

    public LanguageRules Rules { get; }

    /// <summary>How many words the longest phrase has that the index knows.</summary>
    public int MaxWords { get; }

    private readonly AffixStemmer _stemmer;
    private readonly Alphabet _alphabet;
    private readonly IndexedWord[] _words;
    private readonly SpellingTable _bySpelling;
    private readonly Dictionary<string, CatalogWord> _byStem = [];
    private readonly Dictionary<string, CatalogWord> _byMisspelling;
    private readonly ILookup<CatalogArticle, string> _usualWords;
    private readonly HashSet<string> _otherWords;
    private readonly HashSet<string> _shortHeads;
    private readonly WordPart[] _parts;
    private readonly bool _hasReadings;

    public WordIndex(LanguagePack language)
    {
        ArgumentNullException.ThrowIfNull(language);

        Rules = language.Rules;
        _stemmer = new AffixStemmer(Rules);
        _hasReadings = language.Readings.Count > 0;

        var spellings = GetSpellings(language).ToArray();
        _alphabet = new Alphabet(spellings.Select(spelling => spelling.Folded));
        _words = [.. spellings.Select(spelling => new IndexedWord(spelling.Word, spelling.Folded, _alphabet.Encode(spelling.Folded), spelling.IsReading))];
        _bySpelling = new SpellingTable(Rules.DistinguishesAccents);
        foreach (var word in _words)
        {
            _bySpelling.Add(word.Folded, word.Word);
            _byStem.TryAdd(StemAll(Rules.DistinguishesAccents ? TextFolding.Clean(word.Word.Text) : word.Folded), word.Word);
        }

        _usualWords = _words.Where(word => word.Word.Use != WordUse.Rare && !word.IsReading).ToLookup(word => word.Word.Article, word => word.Folded);
        _byMisspelling = language.Misspellings.ToDictionary(entry => GetSpelling(entry.Key), entry => GetWord(entry.Value));
        _otherWords = [.. language.OtherWords.Select(GetSpelling)];
        _shortHeads = [.. Rules.ShortHeads.Select(head => GetShortSpelling(TextFolding.Clean(head)))];
        _parts = [.. _words.SelectMany(GetParts), .. _byMisspelling.Select(entry => new WordPart(TextFolding.Fold(entry.Key), entry.Value, Mistakes: 1))];
        MaxWords = _words.Select(word => word.Folded).Concat(_byMisspelling.Keys).Max(static text => text.Count(' ') + 1);
        Array.Sort(_parts, static (left, right) => string.CompareOrdinal(left.Text, right.Text));
    }

    /// <summary>Whether the text is a short word that names the article of a compound or a phrase all the same.</summary>
    public bool IsShortHead(string text) => _shortHeads.Contains(GetShortSpelling(text));

    /// <summary>Whether the text is a word that only looks like a mistyped or another form of a known one.</summary>
    public bool IsOtherWord(string text) => _otherWords.Contains(GetSpelling(text));

    public CatalogWord? FindSpelling(string text) => _bySpelling.Find(text);

    /// <summary>Finds the word that a common misspelling or one with wrong accents stands for.</summary>
    public CatalogWord? FindMisspelling(string text)
        => _byMisspelling.GetValueOrDefault(GetSpelling(text)) ?? (IsOtherWord(text) ? null : _bySpelling.FindWithWrongAccents(text));

    /// <summary>Finds a word by its stem; in a phrase the order of its words does not matter.</summary>
    public CatalogWord? FindStem(string text) => IsOtherWord(text) ? null : _byStem.GetValueOrDefault(StemAll(GetSpelling(text)));

    /// <summary>
    /// Brings together what counts as the same entry: another form, another order of the words, or another way to write it. Words of
    /// different articles never do, even if they have the same stem, such as "Pesche" and "Pesce".
    /// </summary>
    public string GetKey(string text)
    {
        var word = FindSpelling(text);
        var spelled = word is not null && (_hasReadings || Rules.DistinguishesAccents) ? TextFolding.Clean(word.Text) : text;
        var stem = StemAll(GetSpelling(Respell(spelled) ?? spelled));
        var owner = _byStem.GetValueOrDefault(stem);
        return word is null || owner is null || owner.Article.Id == word.Article.Id ? stem : stem + KeySeparator + word.Article.Id;
    }

    /// <summary>Names what makes a rare word a kind of its article, such as "himbeer" in "Himbeermarmelade"; empty for just another word, such as "Jogurt".</summary>
    public string GetKind(CatalogWord word)
    {
        if (word.Use != WordUse.Rare)
            return string.Empty;

        var folded = TextFolding.Fold(word.Text);
        var usual = _usualWords[word.Article].FirstOrDefault(usual => IsPart(folded, usual));
        var kind = usual is null ? string.Empty : folded.Replace(usual, string.Empty, StringComparison.Ordinal).Trim();
        return Script.Measure(kind) < MinKindLength ? string.Empty : kind;
    }

    private bool IsLongerForm(WordPart part)
        => part is { Position: 0, Word.Use: WordUse.Rare } && _usualWords[part.Word.Article].Any(usual => part.Text.StartsWith(usual, StringComparison.Ordinal));

    /// <summary>Whether the text is a word that others can follow in a compound, such as "tomaten" and "erdbeer".</summary>
    public bool IsModifier(string text)
    {
        if (Script.Measure(text) < MinModifierLength)
            return false;

        var folded = TextFolding.Simplify(text);
        return FindParts(folded).Any(part => Rules.CompoundLinks.Contains(part.Text[folded.Length..]))
            || Rules.CompoundLinks.Any(link => folded.EndsWith(link, StringComparison.Ordinal) && _bySpelling.Contains(folded[..^link.Length]));
    }

    /// <summary>Writes the text with the letters its other spellings stand for; null when it holds none of them.</summary>
    public string? Respell(string text)
    {
        var respelled = Rules.Spellings.Aggregate(text, static (current, spelling) => current.Replace(spelling.Key, spelling.Value, StringComparison.Ordinal));
        return respelled == text ? null : respelled;
    }

    /// <summary>
    /// Lists what else a text that is still being typed can stand for: another way to write it, a word behind an article such as "ال", a reading
    /// an input method shows in syllables, or a word whose end it still shows in other letters, such as "とm" and "牛nai".
    /// </summary>
    public IEnumerable<string> GetOtherSpellings(string text)
    {
        if (Respell(text) is { } respelled)
            yield return respelled;
        foreach (var prefix in Rules.Prefixes.Where(prefix => text.Length > prefix.Length && text.StartsWith(prefix, StringComparison.Ordinal)))
            yield return text[prefix.Length..];
        if (!_hasReadings)
            yield break;

        if (text.Contains(' '))
            yield return text.Replace(" ", string.Empty);
        if (Script.FindEndOfEastAsian(text) is > 0 and var end && end < text.Length)
            yield return text[..end];
    }

    public IEnumerable<WordStart> FindStarts(string text)
    {
        var folded = TextFolding.Simplify(text);
        return FindParts(folded)
            .Select(part => new WordStart(part.Word, part.Text.Length - folded.Length, part.Position == 0, part.Mistakes, Accents: folded == text ? AccentFit.Open : CompareAccents(text, part), IsLongerForm: IsLongerForm(part)))
            .Where(start => start.Accents > AccentFit.Wrong || !Rules.DistinguishesAccents);
    }

    /// <summary>Finds words whose start differs from the text by typing mistakes: one in short texts, two in long ones.</summary>
    public IEnumerable<WordStart> FindStartsWithMistakes(string text)
    {
        var folded = TextFolding.Simplify(text);
        if (folded.Length > TypoCounter.MaxLength)
            yield break;

        var letters = _alphabet.Encode(folded);
        var counter = new TypoCounter(letters);
        foreach (var word in _words)
        {
            var limit = GetMistakeLimit(folded, word.Word);
            if (limit == 0)
                continue;

            var mistakes = counter.CountToStartOf(word.Letters, limit);
            if (mistakes == 0 && Rules.DistinguishesAccents)
                mistakes = 1;
            if (mistakes > 0 && mistakes <= limit)
                yield return new WordStart(word.Word, Math.Max(0, word.Folded.Length - folded.Length), Mistakes: mistakes, HasSameFirstLetter: word.Letters[0] == letters[0]);
        }
    }

    /// <summary>Finds the word that differs least from the text, and of several the most popular one.</summary>
    public CloseWord? FindClosest(string text) => FindClose(text, MaxMistakes).FirstOrDefault();

    /// <summary>
    /// Finds the usual word that differs from the text by a single typing mistake, unless this is true for words of several articles.
    /// A rare word is less likely what was meant than a word the catalogue does not know, and a reading is right as it is typed.
    /// </summary>
    public CatalogWord? FindOnlyMeant(string text)
    {
        CloseWord[] close = [.. FindClose(text, maxMistakes: 1).Where(found => found.Word.Use != WordUse.Rare)];
        return close.DistinctBy(found => found.Word.Article.Id).Count() == 1 && !close[0].IsReading ? close[0].Word : null;
    }

    private IEnumerable<CloseWord> FindClose(string text, int maxMistakes)
    {
        var folded = TextFolding.Simplify(text);
        if (folded.Length is < MinLettersForMistake or > TypoCounter.MaxLength || IsOtherWord(text))
            return [];

        var letters = _alphabet.Encode(folded);
        var counter = new TypoCounter(letters);
        return _words
            .Select(word => (Word: word, Limit: Math.Min(maxMistakes, GetMistakeLimit(folded, word.Word))))
            .Where(candidate => candidate.Limit > 0 && Math.Abs(candidate.Word.Letters.Length - letters.Length) <= candidate.Limit && IsLikelyMeant(folded, candidate.Word.Folded))
            .Select(candidate => (candidate.Word, candidate.Limit, Mistakes: counter.CountTo(candidate.Word.Letters, candidate.Limit)))
            .Where(found => found.Mistakes > 0 && found.Mistakes <= found.Limit && HaveSameHan(folded, found.Word.Folded))
            .OrderByDescending(found => GetScore(found.Word, found.Mistakes, letters[0]))
            .Select(found => new CloseWord(found.Word.Word, found.Word.Folded, found.Word.IsReading, found.Mistakes));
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

    private static bool StartAlike(string text, string word) => text[0] == word[0] || (word.Length > 1 && text.AsSpan(0, 2).SequenceEqual([word[1], word[0]]));

    /// <summary>Whether two texts have the same Chinese characters. Input methods offer them as a whole, so none is ever mistyped: "ジップロック大" is a large "ジップロック".</summary>
    private static bool HaveSameHan(string text, string word) => text.Where(Script.IsHan).SequenceEqual(word.Where(Script.IsHan));

    /// <summary>Whether a text starts or ends with the word, or has it between others.</summary>
    private static bool IsPart(string text, string word)
        => text.StartsWith(word, StringComparison.Ordinal) || text.EndsWith(word, StringComparison.Ordinal) || text.Contains($" {word} ", StringComparison.Ordinal);

    private static bool HaveSameLetters(string text, string word) => text.Order().SequenceEqual(word.Order());

    /// <summary>Writes a text as the language compares it, which is with its accents only when they make other words.</summary>
    private string GetSpelling(string text) => Rules.DistinguishesAccents ? TextFolding.Clean(text) : TextFolding.Fold(text);

    /// <summary>Writes a word that is so short that its accents matter in every language with Latin letters: "Symbol" does not end with "Öl".</summary>
    private string GetShortSpelling(string text) => text.Length > 0 && Script.IsLatin(text[0]) ? text : GetSpelling(text);

    /// <summary>Reduces every word of the text to its stem and puts them in a fixed order.</summary>
    private string StemAll(string text)
        => text.Contains(' ') ? string.Join(' ', text.Split(' ').Select(_stemmer.Stem).Order(StringComparer.Ordinal)) : _stemmer.Stem(text);

    private static IEnumerable<(CatalogWord Word, string Folded, bool IsReading)> GetSpellings(LanguagePack language)
    {
        foreach (var word in language.Words)
        {
            yield return (word, TextFolding.Fold(word.Text), false);
            foreach (var reading in language.Readings.GetValueOrDefault(word.Text, []))
                yield return (word, TextFolding.Fold(reading), true);
        }
    }

    private CatalogWord GetWord(string text) => FindSpelling(TextFolding.Clean(text)) ?? throw new ArgumentException($"The catalogue has no word '{text}'.", nameof(text));

    /// <summary>Lists where the search for the start of a word can begin: at each word of a phrase and, as nothing separates them, at each Chinese character.</summary>
    private static IEnumerable<WordPart> GetParts(IndexedWord word)
    {
        yield return new WordPart(word.Folded, word.Word);
        var position = 0;
        for (var i = 1; i < word.Folded.Length; i++)
        {
            if (word.Folded[i - 1] == ' ' || Script.IsHan(word.Folded[i]))
                yield return new WordPart(word.Folded[i..], word.Word, ++position);
        }
    }

    private static AccentFit CompareAccents(string typed, WordPart part)
    {
        var word = TextFolding.Clean(part.Word.Text);
        for (var i = 0; i < part.Position; i++)
            word = word[(word.IndexOf(' ') + 1)..];
        return Accents.Compare(typed, word);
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
