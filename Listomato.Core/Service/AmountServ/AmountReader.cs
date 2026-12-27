using System.Globalization;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Finds amounts among the tokens of an entry.</summary>
internal sealed class AmountReader
{
    private const string TimesLetter = "x";

    private readonly Dictionary<string, AmountUnit> _units = [];
    private readonly Dictionary<string, decimal> _numbers;
    private readonly string[][] _inexact;
    private readonly HashSet<string> _connectors;

    public AmountReader(AmountRules rules)
    {
        _numbers = rules.Numbers.ToDictionary(number => TextFolding.Fold(number.Key), number => number.Value);
        _inexact = [.. rules.Inexact.Select(phrase => TextFolding.Fold(phrase).Split(' ')).OrderByDescending(words => words.Length)];
        _connectors = [.. rules.Connectors.Select(TextFolding.Fold)];
        foreach (var unit in rules.Units)
            foreach (var name in unit.Also.Append(unit.Many ?? unit.One).Append(unit.One))
                _units.TryAdd(TextFolding.Fold(name), unit);
    }

    public bool NeedsConnector => _connectors.Count > 0;

    /// <summary>Whether the token is a word such as the "of" in "a can of tomatoes".</summary>
    public bool IsConnector(AmountToken token) => _connectors.Contains(TextFolding.Fold(token.Text));

    /// <summary>Finds a unit that is written out in its singular, such as "Dose".</summary>
    public AmountUnit? FindSingleUnit(AmountToken token)
    {
        var name = TextFolding.Fold(token.Text);
        return _units.TryGetValue(name, out var unit) && TextFolding.Fold(unit.One) == name ? unit : null;
    }

    /// <summary>Reads the amount that starts at a token; <paramref name="end"/> is the token behind it.</summary>
    public Amount? Read(List<AmountToken> tokens, int start, out int end)
    {
        if (ReadInexact(tokens, start, out end) is { } inexact)
            return inexact;
        if (start >= tokens.Count || ReadNumber(tokens[start].Text) is not { } value)
            return null;

        end++;
        if (end < tokens.Count && tokens[end].Text is AmountTokenizer.Times or TimesLetter)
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
            if (end <= tokens.Count && tokens[start..end].Select(token => TextFolding.Fold(token.Text)).SequenceEqual(words))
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

    /// <summary>Reads the name of a unit and returns its id.</summary>
    private string? ReadUnit(List<AmountToken> tokens, ref int end)
    {
        if (end >= tokens.Count || !_units.TryGetValue(TextFolding.Fold(tokens[end].Text), out var unit))
            return null;

        end++;
        return unit.Id;
    }

    private decimal? ReadNumber(string text)
    {
        if (Fractions.Find(text) is { } fraction)
            return fraction;
        if (!char.IsDigit(text[0]))
            return _numbers.TryGetValue(TextFolding.Fold(text), out var spelled) ? spelled : null;

        return decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) && number > 0 ? number : null;
    }
}
