using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Cuts entries into tokens and finds amounts among them.</summary>
internal sealed class AmountReader
{
    /// <summary>What is typed for the sign: the Latin and the Cyrillic letter that look like it, and the star.</summary>
    private static readonly string[] _timesSigns = [AmountTokenizer.Times, "x", "х", "*"];

    private readonly JoinedAmounts? _joined;
    private readonly WordTable<string> _units;
    private readonly WordTable<AmountUnit> _singleUnits;
    private readonly WordTable<decimal> _numbers;
    private readonly HashSet<string> _connectors;
    private readonly string[][] _inexact;

    public AmountReader(LanguagePack language)
    {
        ArgumentNullException.ThrowIfNull(language);

        var amounts = language.Amounts;
        _joined = amounts.JoinsAmounts ? new JoinedAmounts(amounts) : null;
        _units = new WordTable<string>(language.Rules.DistinguishesAccents);
        _singleUnits = new WordTable<AmountUnit>(language.Rules.DistinguishesAccents);
        _numbers = new WordTable<decimal>(language.Rules.DistinguishesAccents);
        _connectors = [.. amounts.Connectors.Select(TextFolding.Clean)];
        _inexact = [.. amounts.Inexact.Select(phrase => TextFolding.Clean(phrase).Split(' ')).OrderByDescending(words => words.Length)];

        foreach (var (word, number) in amounts.Numbers)
            _numbers.Add(word, number);
        foreach (var unit in amounts.Units)
        {
            _singleUnits.Add(unit.One, unit);
            foreach (var name in unit.Names)
                _units.Add(name, unit.Id);
        }

        foreach (var counter in amounts.Counters)
            _units.Add(counter, counter);
    }

    public bool NeedsConnector => _connectors.Count > 0;

    public List<AmountToken> ReadTokens(string text)
    {
        var tokens = AmountTokenizer.Read(text);
        return _joined?.Cut(tokens) ?? tokens;
    }

    /// <summary>Whether the token is a word such as the "of" in "a can of tomatoes".</summary>
    public bool IsConnector(AmountToken token) => _connectors.Contains(TextFolding.Clean(token.Text));

    /// <summary>Finds a unit that is written out in its singular, such as "Dose".</summary>
    public AmountUnit? FindSingleUnit(AmountToken token) => _singleUnits.TryFind(token.Text, out var unit) ? unit : null;

    /// <summary>Reads the amount that starts at a token; <paramref name="end"/> is the token behind it.</summary>
    public Amount? Read(List<AmountToken> tokens, int start, out int end)
    {
        if (ReadInexact(tokens, start, out end) is { } inexact)
            return inexact;
        if (start >= tokens.Count || ReadNumber(tokens[start].Text) is not { } value)
            return null;

        end++;
        if (end < tokens.Count && _timesSigns.Contains(tokens[end].Text, StringComparer.OrdinalIgnoreCase))
        {
            end++;
            return new Amount(value, null, ReadSize(tokens, ref end));
        }

        return new Amount(value, ReadUnit(tokens, ref end));
    }

    private Amount? ReadInexact(List<AmountToken> tokens, int start, out int end)
    {
        foreach (var words in _inexact)
        {
            end = start + words.Length;
            if (end <= tokens.Count && tokens[start..end].Select(token => TextFolding.Clean(token.Text)).SequenceEqual(words))
                return new Amount(null, string.Join(' ', tokens[start..end].Select(token => token.Text)));
        }

        end = start;
        return null;
    }

    /// <summary>Reads the "500 g" of "2 x 500 g".</summary>
    private Amount? ReadSize(List<AmountToken> tokens, ref int end)
    {
        var next = end + 1;
        if (end >= tokens.Count || ReadNumber(tokens[end].Text) is not { } size || ReadUnit(tokens, ref next) is not { } unit)
            return null;

        end = next;
        return new Amount(size, unit);
    }

    /// <summary>Reads the name of a unit and returns its id, which is the word itself for a counter.</summary>
    private string? ReadUnit(List<AmountToken> tokens, ref int end)
    {
        if (end >= tokens.Count || !_units.TryFind(tokens[end].Text, out var unit))
            return null;

        end++;
        return unit;
    }

    private decimal? ReadNumber(string text)
    {
        if (Fractions.Find(text) is { } fraction)
            return fraction;
        if (!char.IsDigit(text[0]))
            return _numbers.TryFind(text, out var spelled) ? spelled : null;

        return Numbers.Read(text);
    }
}
