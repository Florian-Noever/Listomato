using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Finds values by phrases of one or more words, such as "a few", whatever case and accents they are typed in.</summary>
internal sealed class PhraseTable<T>
{
    private readonly WordTable<T> _phrases;
    private readonly int _maxWords;

    public PhraseTable(IEnumerable<KeyValuePair<string, T>> phrases, bool distinguishesAccents)
    {
        ArgumentNullException.ThrowIfNull(phrases);

        _phrases = new WordTable<T>(distinguishesAccents);
        foreach (var (phrase, value) in phrases)
        {
            var words = AmountTokenizer.Read(phrase);
            _phrases.Add(Join(words), value);
            _maxWords = Math.Max(_maxWords, words.Count);
        }
    }

    /// <summary>Finds the longest phrase that starts at the token <paramref name="end"/>, which then becomes the one behind it.</summary>
    public bool TryFind(List<AmountToken> tokens, ref int end, out T? value)
    {
        for (var count = Math.Min(_maxWords, CountWords(tokens, end)); count > 0; count--)
        {
            if (!_phrases.TryFind(Join(tokens.GetRange(end, count)), out value))
                continue;

            end += count;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>Counts the words from a token on, up to a sign such as "½", which the comparison of texts leaves out.</summary>
    private static int CountWords(List<AmountToken> tokens, int start) => tokens.Skip(start).TakeWhile(token => TextFolding.Clean(token.Text).Length > 0).Count();

    private static string Join(IEnumerable<AmountToken> tokens) => string.Join(' ', tokens.Select(token => token.Text));
}
