using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Matching;

namespace Listomato.Core.Service.MatchingServ;

internal sealed class ArticleMatcher : IArticleMatcher
{
    private const int MinWordLength = 3;
    private const int MinTypoLength = 4;
    private const int MinModifierLength = 3;
    private const int MinLongHeadLength = 5;
    private const int PopularFrom = 5;
    private const string Hyphen = "-";

    private readonly WordIndex _index;
    private readonly HashSet<string> _shortHeads;
    private readonly Dictionary<string, string> _keys = [];

    public ArticleMatcher(WordIndex index)
    {
        _index = index;
        _shortHeads = [.. index.Rules.ShortHeads.Select(TextFolding.Fold)];
    }

    public ArticleMatch? Match(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var match = MatchSpellings(TextFolding.Fold(text));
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
        var folded = TextFolding.Fold(text);
        return folded.Length == 0 ? text.Trim() : _index.StemAll(_index.Respell(folded) ?? folded);
    }

    /// <summary>"Himbeer-Joghurt" is a kind of "Joghurt" like "Himbeerjoghurt", even where the first word of a phrase counts.</summary>
    private ArticleMatch? MatchWithoutHyphens(string text)
        => text.Contains(Hyphen) && MatchSpellings(TextFolding.Fold(text.Replace(Hyphen, string.Empty))) is { Kind: not MatchKind.Typo } match ? match : null;

    private ArticleMatch? MatchSpellings(string text)
    {
        var match = MatchFolded(text);
        if (match is { Kind: MatchKind.Spelling } || _index.Respell(text) is not { } respelled)
            return match;

        var other = MatchFolded(respelled);
        return other is not null && (match is null || other.Kind < match.Kind) ? other : match;
    }

    private ArticleMatch? MatchFolded(string text)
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
        for (var length = words.Length - 1; length > 1; length--)
            for (var start = words.Length - length; start >= 0; start--)
                if (MatchKnown(string.Join(' ', words, start, length)) is { } part)
                    return part with { Kind = MatchKind.Part };

        return null;
    }

    /// <summary>Finds the word that names the article. A mistake in a single word counts less than one in the whole phrase.</summary>
    private ArticleMatch? MatchHeadOf(string text, string[] words)
    {
        var possible = words
            .Where((word, position) => position == words.Length - 1 || !IsFirstPartOfCompound(word, words[position + 1]))
            .Where(word => word.Length >= MinWordLength || _shortHeads.Contains(word));
        var matches = (_index.Rules.HeadPosition == HeadPosition.First ? possible : possible.Reverse())
            .Select(MatchWord)
            .OfType<ArticleMatch>()
            .Select(match => match.Kind < MatchKind.Part ? match with { Kind = MatchKind.Part } : match)
            .ToArray();
        return matches.FirstOrDefault(match => match.Kind <= MatchKind.Compound)
            ?? matches.FirstOrDefault(match => match.Kind == MatchKind.UncertainCompound)
            ?? CreateTypo(_index.FindClosest(text))
            ?? matches.FirstOrDefault();
    }

    /// <summary>Whether two words are a compound written apart: "Himbeer Eis" is ice cream, as "Himbeer" only occurs in front of others.</summary>
    private bool IsFirstPartOfCompound(string word, string next)
        => _index.FindSpelling(word) is null && _index.IsModifier(word) && MatchWord(next) is { Kind: <= MatchKind.Compound };

    /// <summary>
    /// A compound counts for sure when its first part is known too. Otherwise one mistake in a popular word is likelier:
    /// "Knoblach" is a mistyped "Knoblauch" and no kind of "Lachs".
    /// </summary>
    private ArticleMatch? MatchWord(string word)
    {
        if ((MatchKnown(word) ?? MatchWithoutSpace(word)) is { } known)
            return known;

        var compound = MatchCompound(word);
        if (compound is { Kind: MatchKind.Compound } || word.Length < MinTypoLength)
            return compound;

        var typo = _index.FindClosest(word);
        if (compound is not null && typo is not { Mistakes: 1, Word.Article.Popularity: >= PopularFrom })
            return compound;

        return CreateTypo(typo);
    }

    /// <summary>Finds words the catalogue has in two, such as "soymilk".</summary>
    private ArticleMatch? MatchWithoutSpace(string word)
        => Enumerable.Range(1, word.Length - 1).Select(space => _index.FindSpelling(word.Insert(space, " "))).FirstOrDefault(found => found is not null) is { } split ? new ArticleMatch(split, MatchKind.Stem) : null;

    private static ArticleMatch? CreateTypo(CloseWord? close) => close is null ? null : new ArticleMatch(close.Word, MatchKind.Typo);

    /// <summary>
    /// Finds the word a compound ends with, the longest one unless only a shorter one leaves a known word in front. Only such a known word
    /// allows other forms at the end: "Lachsfilets" is fillet, but "frischer" has nothing to do with "Schere".
    /// </summary>
    private ArticleMatch? MatchCompound(string word)
    {
        ArticleMatch? longest = null;
        for (var start = MinModifierLength; start < word.Length; start++)
        {
            var head = word[start..];
            if (head.Length < MinLongHeadLength && !_shortHeads.Contains(head))
                continue;

            if (_index.IsModifier(word[..start]) && (_index.FindSpelling(head) ?? _index.FindStem(head)) is { } known)
                return new ArticleMatch(known, MatchKind.Compound);

            if (longest is null && _index.FindSpelling(head) is { } possible)
                longest = new ArticleMatch(possible, MatchKind.UncertainCompound);
        }

        return longest;
    }
}
