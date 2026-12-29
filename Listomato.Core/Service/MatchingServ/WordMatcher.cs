using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Matching;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>Finds the article of a single word, also in compounds, in texts without spaces and with typing mistakes.</summary>
internal sealed class WordMatcher
{
    private const int MinModifierLength = 3;
    private const int MinLongHeadLength = 5;
    private const int MaxPartLength = 20;
    private const int PopularFrom = 5;

    private readonly WordIndex _index;

    public WordMatcher(WordIndex index)
    {
        _index = index;
    }

    public static ArticleMatch? CreateTypo(CloseWord? close) => close is null ? null : new ArticleMatch(close.Word, MatchKind.Typo);

    /// <summary>Finds what the catalogue knows as a whole: by its spelling, as another form or as a common misspelling.</summary>
    public ArticleMatch? MatchKnown(string text)
    {
        if (_index.FindSpelling(text) is { } spelled)
            return new ArticleMatch(spelled, MatchKind.Spelling);
        if (_index.FindMisspelling(text) is { } meant)
            return new ArticleMatch(meant, MatchKind.Typo);

        return _index.FindStem(text) is { } related ? new ArticleMatch(related, MatchKind.Stem) : null;
    }

    /// <summary>
    /// A compound counts for sure when its first part is known too. Otherwise one mistake in a popular word is likelier:
    /// "Knoblach" is a mistyped "Knoblauch" and no kind of "Lachs".
    /// </summary>
    public ArticleMatch? Match(string word)
    {
        if ((MatchKnown(word) ?? MatchWithoutSpace(word)) is { } known)
            return known;
        if (_index.IsOtherWord(word))
            return null;

        var compound = MatchCompound(word);
        if (compound is { Kind: MatchKind.Compound })
            return compound;

        var typo = _index.FindClosest(word);
        return compound is not null && typo is not { Mistakes: 1, Word.Article.Popularity: >= PopularFrom } ? compound : CreateTypo(typo);
    }

    /// <summary>Finds words the catalogue has in two, such as "soymilk".</summary>
    private ArticleMatch? MatchWithoutSpace(string word)
        => Enumerable.Range(1, word.Length - 1).Select(space => _index.FindSpelling(word.Insert(space, " "))).FirstOrDefault(found => found is not null) is { } split ? new ArticleMatch(split, MatchKind.Stem) : null;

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
            if (Script.Measure(modifier) < MinModifierLength || !CanBeHead(head) || IsBehindNumber(word, word.Length - length))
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
        {
            var starts = Enumerable.Range(0, text.Length - length + 1).Where(start => !IsBehindNumber(text, start));
            CatalogWord[] known = [.. PutHeadFirst(starts).Select(start => text.Substring(start, length)).Where(CanBeHead).Select(_index.FindSpelling).OfType<CatalogWord>()];
            if (known.Length > 0)
                return new ArticleMatch(known[Flavours.FindProduct(known)], MatchKind.UncertainCompound);
        }

        return null;
    }

    /// <summary>Whether a part starts behind a number and is a unit for this reason, as "米" is no rice but metres in "数据线2米".</summary>
    private static bool IsBehindNumber(string text, int start) => start > 0 && char.IsDigit(text[start - 1]);

    private IEnumerable<int> PutHeadFirst(IEnumerable<int> positions) => _index.Rules.HeadPosition == HeadPosition.First ? positions : positions.Reverse();

    private bool CanBeHead(string word) => Script.Measure(word) >= MinLongHeadLength || _index.IsShortHead(word);
}
