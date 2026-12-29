using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Matching;

namespace Listomato.Core.Service.MatchingServ;

internal sealed class ArticleMatcher : IArticleMatcher
{
    private const int MinWordLength = 3;
    private const string Hyphen = "-";

    private static readonly HashSet<Department> _preparedFood =
        [Department.Bakery, Department.Meat, Department.Chilled, Department.Pantry, Department.Sweets, Department.Drinks, Department.Frozen];

    private readonly WordIndex _index;
    private readonly WordMatcher _words;
    private readonly Dictionary<string, string> _keys = [];

    public ArticleMatcher(WordIndex index)
    {
        _index = index;
        _words = new WordMatcher(index);
    }

    public ArticleMatch? Match(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var match = MatchSpellings(TextFolding.Clean(text));
        return match is not null && (match.Kind < MatchKind.Part || match.Word.Text.Contains(' ')) ? match : MatchWithoutHyphens(text) ?? match;
    }

    public string GetKey(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!_keys.TryGetValue(text, out var key))
            _keys[text] = key = CreateKey(text);

        return key;
    }

    private string CreateKey(string text)
    {
        var cleaned = TextFolding.Clean(text);
        return cleaned.Length == 0 ? text.Trim() : _index.GetKey(cleaned);
    }

    /// <summary>"Himbeer-Joghurt" is a kind of "Joghurt" like "Himbeerjoghurt", even where the first word of a phrase counts.</summary>
    private ArticleMatch? MatchWithoutHyphens(string text)
        => text.Contains(Hyphen) && MatchSpellings(TextFolding.Clean(text.Replace(Hyphen, string.Empty))) is { Kind: not MatchKind.Typo } match ? match : null;

    private ArticleMatch? MatchSpellings(string text)
    {
        var match = MatchText(text);
        if (match is { Kind: MatchKind.Spelling } || _index.Respell(text) is not { } respelled)
            return match;

        var other = MatchText(respelled);
        return other is not null && (match is null || GetRank(other) < GetRank(match)) ? other : match;
    }

    /// <summary>A mistyped phrase says more than one with a known word in it.</summary>
    private static MatchKind GetRank(ArticleMatch match) => match.Kind == MatchKind.Typo && match.Word.Text.Contains(' ') ? MatchKind.Stem : match.Kind;

    private ArticleMatch? MatchText(string text)
    {
        if (text.Length == 0)
            return null;

        return text.Contains(' ') ? MatchPhrase(text) : _words.Match(text);
    }

    private ArticleMatch? MatchPhrase(string text)
    {
        if (_words.MatchKnown(text) is { } known)
            return known;
        if (_index.IsOtherWord(text))
            return null;

        var words = text.Split(' ');
        return _words.MatchKnown(string.Concat(words)) ?? MatchHeadOf(text, words);
    }

    /// <summary>
    /// Finds the words that name the article, unless a whole phrase was mistyped: "olive oyl" has nothing to do with olives. Its mistakes
    /// have to be in words that mean nothing by themselves, as "red bears" are no "Red beans".
    /// </summary>
    private ArticleMatch? MatchHeadOf(string text, string[] words)
    {
        var typo = _index.FindClosest(text);
        var mistyped = typo is null ? [] : FindMistypedWords(words, typo.Word);
        if (mistyped.Any(MeansSomething))
            typo = null;
        if (typo is { Mistakes: 1 } && mistyped.Length > 0)
            return WordMatcher.CreateTypo(typo);

        var parts = MatchParts(words);
        return FindHead(parts)
            ?? parts.Find(part => part is { Kind: MatchKind.UncertainCompound })
            ?? WordMatcher.CreateTypo(typo)
            ?? parts.Find(part => part is not null);
    }

    /// <summary>Lists the words that differ from those of the phrase that is meant; none when a space is missing or too much.</summary>
    private static string[] FindMistypedWords(string[] words, CatalogWord phrase)
    {
        var meant = TextFolding.Fold(phrase.Text).Split(' ');
        return words.Length == meant.Length ? [.. words.Where((word, position) => TextFolding.Simplify(word) != meant[position])] : [];
    }

    /// <summary>Whether a part of a phrase is a word by itself. For a syllable of a longer word that says little, unless it is known to be something else.</summary>
    private bool MeansSomething(string text)
        => _index.IsOtherWord(text) || (!_index.Rules.SeparatesSyllables && (_index.FindSpelling(text) is not null || _index.FindStem(text) is not null));

    /// <summary>
    /// Takes a phrase apart from the end on that names the article. The parts are groups of words the catalogue knows together, and single
    /// words, which can be unknown.
    /// </summary>
    private List<ArticleMatch?> MatchParts(string[] words)
    {
        List<ArticleMatch?> parts = [];
        for (var passed = 0; passed < words.Length;)
        {
            var position = _index.Rules.HeadPosition == HeadPosition.First ? passed : words.Length - 1 - passed;
            var part = MatchPhraseAt(words, position, out var length) ?? MatchWordAt(words, position);
            parts.Add(part is { Kind: < MatchKind.Part } ? part with { Kind = MatchKind.Part } : part);
            passed += length;
        }

        return parts;
    }

    /// <summary>Finds the longest group of neighbouring words the catalogue knows together. It has to start at the position, or to end there where the last word counts.</summary>
    private ArticleMatch? MatchPhraseAt(string[] words, int position, out int length)
    {
        var isStart = _index.Rules.HeadPosition == HeadPosition.First;
        for (length = Math.Min(isStart ? words.Length - position : position + 1, _index.MaxWords); length > 1; length--)
            if (_words.MatchKnown(string.Join(' ', words, isStart ? position : position - length + 1, length)) is { } known)
                return known with { Kind = MatchKind.Part };

        length = 1;
        return null;
    }

    private ArticleMatch? MatchWordAt(string[] words, int position)
    {
        var word = words[position];
        var isLongEnough = Script.Measure(word) >= MinWordLength || _index.IsShortHead(word);
        return isLongEnough && (position == words.Length - 1 || !IsFirstPartOfCompound(word, words[position + 1])) ? _words.Match(word) : null;
    }

    /// <summary>Whether two words are a compound written apart: "Himbeer Eis" is ice cream, as "Himbeer" only occurs in front of others.</summary>
    private bool IsFirstPartOfCompound(string word, string next)
        => _index.Rules.CompoundHead == HeadPosition.Last && _index.FindSpelling(word) is null && _index.IsModifier(word) && _words.Match(next) is { Kind: <= MatchKind.Compound };

    /// <summary>
    /// Finds the first part that is known for sure. In languages that put words together, fruit and vegetables next to other food are its
    /// flavour: "framboos jam" is jam, and "yogurt strawberry" is yogurt.
    /// </summary>
    private ArticleMatch? FindHead(List<ArticleMatch?> parts)
    {
        ArticleMatch[] sure = [.. parts.SkipWhile(part => !IsSure(part)).TakeWhile(IsSure).OfType<ArticleMatch>()];
        var putsWordsTogether = _index.Rules.CompoundHead is not null || _index.Rules.HeadPosition == HeadPosition.Last;
        var product = putsWordsTogether ? Array.Find(sure, part => part.Word.Article.Department != Department.Produce) : null;
        return product is not null && _preparedFood.Contains(product.Word.Article.Department) ? product : sure.FirstOrDefault();
    }

    private static bool IsSure(ArticleMatch? match) => match is { Kind: <= MatchKind.Compound };
}
