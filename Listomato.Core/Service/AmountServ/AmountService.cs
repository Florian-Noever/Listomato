using System.Globalization;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Matching;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

internal sealed class AmountService : IAmountService
{
    private const string Times = "×";
    private const string TimesLetter = "x";
    private const string NumberFormat = "0.###";
    private const string ListSeparator = " + ";
    private const string Brackets = "()";
    private const int MaxBareCount = 99;
    private const int MinContainerLength = 3;
    private const int SmallUnitsPerLargeUnit = 1000;

    private static readonly Dictionary<string, decimal> _fractions = new() { ["¼"] = 0.25m, ["½"] = 0.5m, ["¾"] = 0.75m };
    private static readonly Dictionary<string, string> _writtenFractions = new() { ["1/4"] = "¼", ["1/2"] = "½", ["3/4"] = "¾" };
    private static readonly Dictionary<string, string> _largeUnits = new() { ["g"] = "kg", ["ml"] = "l" };

    private readonly IArticleMatcher _matcher;
    private readonly AmountRules _rules;
    private readonly Dictionary<string, AmountUnit> _units;
    private readonly Dictionary<string, AmountUnit> _unitsByName = [];
    private readonly Dictionary<string, decimal> _numbers;
    private readonly string[][] _inexact;

    public AmountService(LanguagePack language, IArticleMatcher matcher)
    {
        _matcher = matcher;
        _rules = language.Amounts;
        _numbers = _rules.Numbers.ToDictionary(number => TextFolding.Fold(number.Key), number => number.Value);
        _inexact = [.. _rules.Inexact.Select(phrase => TextFolding.Fold(phrase).Split(' ')).OrderByDescending(words => words.Length)];
        _units = _rules.Units.ToDictionary(unit => unit.Id);
        foreach (var unit in _rules.Units)
            foreach (var name in unit.Also.Append(unit.Many ?? unit.One).Append(unit.One))
                _unitsByName.TryAdd(TextFolding.Fold(name), unit);
    }

    public ParsedEntry Split(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var text = WriteFractions(entry.Trim());
        var tokens = GetTokens(text);
        if (!tokens.Exists(IsFraction) && _matcher.Match(text) is { Kind: MatchKind.Spelling })
            return new ParsedEntry(text, null);

        return SplitStart(text, tokens) ?? SplitContainer(text, tokens, IsKnown) ?? SplitEnd(text, tokens) ?? new ParsedEntry(text, null);
    }

    public ParsedEntry SplitUnfinished(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var text = WriteFractions(entry.Trim());
        var tokens = GetTokens(text);
        return SplitStart(text, tokens) ?? SplitContainer(text, tokens, static _ => true) ?? new ParsedEntry(text, null);
    }

    public Amount? Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var tokens = GetTokens(text.Trim());
        if (tokens.Count == 0)
            return null;

        return ReadAmount(tokens, 0, out var end) is { } amount && end == tokens.Count ? amount : new Amount(null, text.Trim());
    }

    public string Format(Amount amount)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (amount.Value is not { } value)
            return amount.Unit ?? "";
        if (amount.Size is { } size)
            return $"{FormatNumber(value)} {Times} {Format(size)}";
        if (amount.Unit is null)
            return _fractions.FirstOrDefault(fraction => fraction.Value == value).Key ?? FormatNumber(value) + Times;

        return $"{FormatNumber(value)} {GetUnitName(amount.Unit, value)}";
    }

    public Amount Add(Amount first, Amount second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        if (first == second && first.Value is null)
            return first;
        if (first.Unit != second.Unit)
            (first, second) = (Enlarge(first, second.Unit), Enlarge(second, first.Unit));
        return first.Unit == second.Unit && first.Size == second.Size && first.Value + second.Value is { } sum ? first with { Value = sum } : new Amount(null, Format(first) + ListSeparator + Format(second));
    }

    /// <summary>Turns a small unit into the large one it is part of, when that is the wanted one.</summary>
    private static Amount Enlarge(Amount amount, string? wanted)
        => amount.Unit is not null && wanted is not null && _largeUnits.GetValueOrDefault(amount.Unit) == wanted ? new Amount(amount.Value / SmallUnitsPerLargeUnit, wanted) : amount;

    private static string WriteFractions(string text) => _writtenFractions.Aggregate(text, static (current, fraction) => current.Replace(fraction.Key, fraction.Value, StringComparison.Ordinal));

    private static bool IsFraction(AmountToken token) => _fractions.ContainsKey(token.Text);

    private bool IsKnown(string name) => _matcher.Match(name) is { Kind: < MatchKind.Typo };

    private string GetUnitName(string unit, decimal value)
    {
        if (!_units.TryGetValue(unit, out var known))
            return unit;

        return value == 1 ? known.One : known.Many ?? known.One;
    }

    private string FormatNumber(decimal value) => value.ToString(NumberFormat, CultureInfo.InvariantCulture).Replace(".", _rules.DecimalSeparator, StringComparison.Ordinal);

    /// <summary>Reads "2 kg Kartoffeln". A number written as a word counts, too, but "eine Gurke" is just a cucumber.</summary>
    private ParsedEntry? SplitStart(string text, List<AmountToken> tokens)
    {
        if (ReadAmount(tokens, 0, out var end) is not { } amount)
            return null;

        while (end < tokens.Count && _rules.Connectors.Contains(TextFolding.Fold(tokens[end].Text)))
            end++;
        if (end == tokens.Count || !tokens[end].IsApart || !char.IsLetter(tokens[end].Text[0]))
            return null;

        var isArticle = amount == new Amount(1, null) && !char.IsDigit(text[0]);
        return new ParsedEntry(text[tokens[end].Start..], isArticle ? null : amount);
    }

    /// <summary>Reads "Dose Mais", which means one, when something known follows. Languages with a word like "of" need it: a "can opener" is no can.</summary>
    private ParsedEntry? SplitContainer(string text, List<AmountToken> tokens, Func<string, bool> isWanted)
    {
        if (tokens.Count < 2 || tokens[0].Text.Length < MinContainerLength || _unitsByName.GetValueOrDefault(TextFolding.Fold(tokens[0].Text)) is not { } unit || TextFolding.Fold(unit.One) != TextFolding.Fold(tokens[0].Text))
            return null;

        var start = _rules.Connectors.Contains(TextFolding.Fold(tokens[1].Text)) ? 2 : 1;
        if (start == tokens.Count || (start == 1 && _rules.Connectors.Count > 0))
            return null;

        var name = text[tokens[start].Start..];
        return isWanted(name) ? new ParsedEntry(name, new Amount(1, unit.Id)) : null;
    }

    /// <summary>Reads "Kartoffeln 2 kg" and "Milch 3x". A number alone counts only behind something known, as "Vitamin B 12" is a name.</summary>
    private ParsedEntry? SplitEnd(string text, List<AmountToken> tokens)
    {
        for (var start = 1; start < tokens.Count; start++)
        {
            if (!tokens[start].IsApart || ReadAmount(tokens, start, out var end) is not { } amount || end != tokens.Count)
                continue;

            var name = text[..tokens[start].Start].Trim().TrimEnd('(', ',', ':', ' ');
            var isBare = amount.Unit is null && end - start == 1;
            if (!isBare || (amount.Value is >= 1 and <= MaxBareCount && decimal.IsInteger(amount.Value.Value) && _matcher.Match(name) is { Kind: <= MatchKind.Stem }))
                return new ParsedEntry(name, amount);
        }

        return null;
    }

    private Amount? ReadAmount(List<AmountToken> tokens, int start, out int end)
    {
        if (ReadInexact(tokens, start, out end) is { } inexact)
            return inexact;
        if (start >= tokens.Count || ReadNumber(tokens[start].Text) is not { } value)
            return null;

        end++;
        if (end < tokens.Count && tokens[end].Text is Times or TimesLetter)
        {
            end++;
            return new Amount(value, null, ReadPackSize(tokens, ref end));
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
    private Amount? ReadPackSize(List<AmountToken> tokens, ref int end)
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
        if (end >= tokens.Count || !_unitsByName.TryGetValue(TextFolding.Fold(tokens[end].Text), out var unit))
            return null;

        end++;
        return unit.Id;
    }

    private decimal? ReadNumber(string text)
    {
        if (char.IsDigit(text[0]))
            return decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) && number > 0 ? number : null;

        return _fractions.TryGetValue(text, out var fraction) || _numbers.TryGetValue(TextFolding.Fold(text), out fraction) ? fraction : null;
    }

    /// <summary>Cuts the text at spaces and brackets, and between numbers and letters, so that "500g" has two tokens. The full stop of "Pck." is dropped.</summary>
    private static List<AmountToken> GetTokens(string text)
    {
        List<AmountToken> tokens = [];
        var isApart = true;
        for (var start = 0; start < text.Length;)
        {
            if (char.IsWhiteSpace(text[start]) || Brackets.Contains(text[start]))
            {
                isApart = true;
                start++;
                continue;
            }

            var end = start + 1;
            while (end < text.Length && BelongTogether(text, end))
                end++;

            tokens.Add(new AmountToken(text[start..end].TrimEnd('.'), start, isApart));
            isApart = false;
            start = end;
        }

        return tokens.FindAll(token => token.Text.Length > 0);
    }

    private static bool BelongTogether(string text, int index)
    {
        var (before, current) = (text[index - 1], text[index]);
        if (char.IsWhiteSpace(current) || Brackets.Contains(current))
            return false;
        if (char.IsDigit(before) && current is ',' or '.')
            return index + 1 < text.Length && char.IsDigit(text[index + 1]);

        return char.IsDigit(before) || before is ',' or '.' ? char.IsDigit(current) || !char.IsLetter(current) && current.ToString() != Times : !char.IsDigit(current) || before == '-';
    }
}
