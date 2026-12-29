using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Matching;

namespace Listomato.Core.Service.MatchingServ;

internal sealed class ArticleMatcher : IArticleMatcher
{
    private const int MinWordLength = 3;
    private const int MinModifierLength = 3;
    private const int MinLongHeadLength = 5;
    private const int MaxPartLength = 20;
    private const int PopularFrom = 5;
    private const string Hyphen = "-";

    private readonly WordIndex _index;
    private readonly Dictionary<string, string> _keys = [];

    public ArticleMatcher(WordIndex index)
    {
        _index = index;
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
        return other is not null && (match is null || other.Kind < GetRank(match)) ? other : match;
    }

    /// <summary>A mistyped phrase says as much as one with a known word in it.</summary>
    private static MatchKind GetRank(ArticleMatch match) => match.Kind == MatchKind.Typo && match.Word.Text.Contains(' ') ? MatchKind.Part : match.Kind;

    private ArticleMatch? MatchText(string text)
    {
        if (text.Length == 0)
            return null;

        return text.Contains(' ') ? MatchPhrase(text) : MatchWord(text);
    }

    private ArticleMatch? MatchKnown(string text)
    {
        if (_index.FindSpelling(text) is { } spelled)
            return new ArticleMatch(spelled, MatchKind.Spelling);
        if (_index.FindMisspelling(text) is { } meant)
            return new ArticleMatch(meant, MatchKind.Typo);

        return _index.FindStem(text) is { } related ? new ArticleMatch(related, MatchKind.Stem) : null;
    }

    private ArticleMatch? MatchPhrase(string text)
    {
        if (MatchKnown(text) is { } known)
            return known;

        var words = text.Split(' ');
        return MatchPartOf(words) ?? MatchKnown(string.Concat(words)) ?? MatchHeadOf(text, words);
    }

    /// <summary>Finds several neighbouring words the catalogue knows together, the longest part first.</summary>
    private ArticleMatch? MatchPartOf(string[] words)
    {
        for (var length = Math.Min(words.Length - 1, _index.MaxWords); length > 1; length--)
            foreach (var start in PutHeadFirst(Enumerable.Range(0, words.Length - length + 1)))
                if (MatchKnown(string.Join(' ', words, start, length)) is { } part)
                    return part with { Kind = MatchKind.Part };

        return null;
    }

    /// <summary>Finds the word that names the article. A mistake in a single word counts less than one in the whole phrase.</summary>
    private ArticleMatch? MatchHeadOf(string text, string[] words)
    {
        var mistyped = FindMistypedPhrase(text, words);
        if (mistyped is { Mistakes: 1 } && CountWords(mistyped.Word.Text) == words.Length)
            return CreateTypo(mistyped);

        var possible = words
            .Where((word, position) => position == words.Length - 1 || !IsFirstPartOfCompound(word, words[position + 1]))
            .Where(word => Script.Measure(word) >= MinWordLength || _index.IsShortHead(word));
        var matches = PutHeadFirst(possible)
            .Select(MatchWord)
            .OfType<ArticleMatch>()
            .Select(match => match.Kind < MatchKind.Part ? match with { Kind = MatchKind.Part } : match)
            .ToArray();
        return matches.FirstOrDefault(match => match.Kind <= MatchKind.Compound)
            ?? matches.FirstOrDefault(match => match.Kind == MatchKind.UncertainCompound)
            ?? CreateTypo(mistyped)
            ?? matches.FirstOrDefault();
    }

    /// <summary>Finds the phrase that is meant by one such as "olive oyl". Its mistake has to be in a word that means nothing by itself: "red bears" are no "Red beans".</summary>
    private CloseWord? FindMistypedPhrase(string text, string[] words)
    {
        if (_index.FindClosest(text) is not { } closest)
            return null;

        var meant = TextFolding.Fold(closest.Word.Text).Split(' ');
        return words.Length == meant.Length && words.Zip(meant).Any(pair => TextFolding.Simplify(pair.First) != pair.Second && IsWord(pair.First)) ? null : closest;
    }

    private static int CountWords(string text) => text.Count(' ') + 1;

    private bool IsWord(string text) => MatchKnown(text) is not null || _index.IsModifier(text) || _index.IsOtherWord(text);

    private IEnumerable<T> PutHeadFirst<T>(IEnumerable<T> parts) => _index.Rules.HeadPosition == HeadPosition.First ? parts : parts.Reverse();

    /// <summary>Whether two words are a compound written apart: "Himbeer Eis" is ice cream, as "Himbeer" only occurs in front of others.</summary>
    private bool IsFirstPartOfCompound(string word, string next)
        => _index.Rules.CompoundHead == HeadPosition.Last && _index.FindSpelling(word) is null && _index.IsModifier(word) && MatchWord(next) is { Kind: <= MatchKind.Compound };

    /// <summary>
    /// A compound counts for sure when its first part is known too. Otherwise one mistake in a popular word is likelier:
    /// "Knoblach" is a mistyped "Knoblauch" and no kind of "Lachs".
    /// </summary>
    private ArticleMatch? MatchWord(string word)
    {
        if ((MatchKnown(word) ?? MatchWithoutSpace(word)) is { } known)
            return known;

        var compound = MatchCompound(word);
        if (compound is { Kind: MatchKind.Compound })
            return compound;

        var typo = _index.FindClosest(word);
        return compound is not null && typo is not { Mistakes: 1, Word.Article.Popularity: >= PopularFrom } ? compound : CreateTypo(typo);
    }

    /// <summary>Finds words the catalogue has in two, such as "soymilk".</summary>
    private ArticleMatch? MatchWithoutSpace(string word)
        => Enumerable.Range(1, word.Length - 1).Select(space => _index.FindSpelling(word.Insert(space, " "))).FirstOrDefault(found => found is not null) is { } split ? new ArticleMatch(split, MatchKind.Stem) : null;

    private static ArticleMatch? CreateTypo(CloseWord? close) => close is null ? null : new ArticleMatch(close.Word, MatchKind.Typo);

    /// <summary>
    /// Finds the word that names the article in a compound, the longest one unless only a shorter one leaves a known word over. Only such a known
    /// word allows other forms of the first one: "Lachsfilets" is fillet, but "frischer" has nothing to do with "Schere".
    /// </summary>
    private ArticleMatch? MatchCompound(string word)
    {
        if (_index.Rules.CompoundHead is not { } headPosition)
            return null;

        ArticleMatch? longest = null;
        for (var length = Math.Min(word.Length - 1, MaxPartLength); length > 0; length--)
        {
            var (head, modifier) = headPosition == HeadPosition.First ? (word[..length], word[length..]) : (word[^length..], word[..^length]);
            if (Script.Measure(modifier) < MinModifierLength || !CanBeHead(head))
                continue;

            if (_index.IsModifier(modifier) && (_index.FindSpelling(head) ?? _index.FindStem(head)) is { } known)
                return new ArticleMatch(known, MatchKind.Compound);

            if (longest is null && _index.FindSpelling(head) is { } possible)
                longest = new ArticleMatch(possible, MatchKind.UncertainCompound);
        }

        return longest ?? (_index.Rules.SeparatesWords ? null : MatchWithin(word));
    }

    /// <summary>Finds the longest known word anywhere in a text that has no spaces, such as "牛奶" in "牛奶低脂".</summary>
    private ArticleMatch? MatchWithin(string text)
    {
        for (var length = Math.Min(text.Length - 1, MaxPartLength); length > 0; length--)
            foreach (var start in PutHeadFirst(Enumerable.Range(0, text.Length - length + 1)))
                if (text.Substring(start, length) is var part && CanBeHead(part) && _index.FindSpelling(part) is { } known)
                    return new ArticleMatch(known, MatchKind.UncertainCompound);

        return null;
    }

    private bool CanBeHead(string word) => Script.Measure(word) >= MinLongHeadLength || _index.IsShortHead(word);
}
