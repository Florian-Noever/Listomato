namespace Listomato.Core.Service.MatchingServ;

/// <summary>
/// Finds values by words, whatever case and accents they are typed in. Where accents make other words, they can be left out, but not be wrong:
/// in Vietnamese "nam" can mean "năm", which is five, but "nấm" is a mushroom.
/// </summary>
internal sealed class WordTable<T>
{
    private readonly bool _distinguishesAccents;
    private readonly Dictionary<string, T> _byWord = [];
    private readonly Dictionary<string, T> _byPlainWord = [];

    public WordTable(bool distinguishesAccents)
    {
        _distinguishesAccents = distinguishesAccents;
    }

    /// <summary>Adds a word, unless there is one that is written the same.</summary>
    public void Add(string word, T value)
    {
        _byWord.TryAdd(TextFolding.Clean(word), value);
        _byPlainWord.TryAdd(TextFolding.Fold(word), value);
    }

    public bool TryFind(string text, out T? value)
    {
        var word = TextFolding.Clean(text);
        var plainWord = TextFolding.Simplify(word);
        if (_byWord.TryGetValue(word, out value))
            return true;

        return (!_distinguishesAccents || word == plainWord) && _byPlainWord.TryGetValue(plainWord, out value);
    }
}
