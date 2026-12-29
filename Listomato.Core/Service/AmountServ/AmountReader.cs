using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Cuts entries into tokens and finds amounts among them.</summary>
internal sealed class AmountReader
{
    /// <summary>A single letter in front of a number can be a size, as in "gloves L 2".</summary>
    private const int MinLeadingUnitLength = 2;

    /// <summary>What is typed for "times": its signs, and the Latin and the Cyrillic letter that look like it.</summary>
    private static readonly HashSet<string> _timesSigns = new([.. AmountTokenizer.TimesSigns.Select(sign => sign.ToString()), "x", "ｘ", "х"], StringComparer.OrdinalIgnoreCase);

    private readonly JoinedAmounts? _joined;
    private readonly PhraseTable<string> _units;
    private readonly WordTable<AmountUnit> _singleUnits;
    private readonly PhraseTable<decimal> _numbers;
    private readonly PhraseTable<decimal> _additions;
    private readonly PhraseTable<Amount> _contractions;
    private readonly PhraseTable<string> _inexact;
    private readonly PhraseTable<string> _properties;
    private readonly HashSet<string> _connectors;
    private readonly HashSet<string> _counters;

    public AmountReader(LanguagePack language)
    {
        ArgumentNullException.ThrowIfNull(language);

        var amounts = language.Amounts;
        _joined = amounts.JoinsAmounts ? new JoinedAmounts(amounts, language.Words.Select(word => word.Text)) : null;
        _units = new PhraseTable<string>(GetUnitNames(amounts), language.Rules.DistinguishesAccents);
        _singleUnits = new WordTable<AmountUnit>(language.Rules.DistinguishesAccents);
        _numbers = new PhraseTable<decimal>(amounts.Numbers, language.Rules.DistinguishesAccents);
        _additions = new PhraseTable<decimal>(amounts.Additions, language.Rules.DistinguishesAccents);
        _inexact = CreateTable(amounts.Inexact, language.Rules);
        _properties = CreateTable(amounts.Properties, language.Rules);
        _connectors = [.. amounts.Connectors.Select(TextFolding.Clean)];
        _counters = [.. amounts.Counters];

        foreach (var unit in amounts.Units)
            _singleUnits.Add(unit.One, unit);
        _contractions = new PhraseTable<Amount>(amounts.Contractions.Select(entry => KeyValuePair.Create(entry.Key, ReadAll(entry.Value))), language.Rules.DistinguishesAccents);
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

    /// <summary>Finds the id of a unit by any of its names. Where two units are called the same, it is the first one.</summary>
    public string? FindUnit(string name)
    {
        var (tokens, end) = (ReadTokens(name), 0);
        return ReadUnit(tokens, ref end) is { } unit && end == tokens.Count ? unit : null;
    }

    /// <summary>Reads a number in front of the name of a unit; <paramref name="end"/> is the token of that name.</summary>
    public decimal? ReadNumberOfUnit(List<AmountToken> tokens, out int end)
    {
        end = 0;
        var next = 0;
        if (ReadNumber(tokens, ref next) is not { } value)
            return null;

        end = next;
        return ReadUnit(tokens, ref next) is null ? null : value;
    }

    /// <summary>Reads the amount that starts at a token; <paramref name="end"/> is the token behind it.</summary>
    public Amount? Read(List<AmountToken> tokens, int start, out int end)
    {
        end = start;
        return _inexact.TryFind(tokens, ref end, out var inexact)
            ? new Amount(null, inexact)
            : ReadContraction(tokens, ref end) ?? ReadRange(tokens, ref end) ?? ReadCount(tokens, ref end) ?? ReadNumberOfUnits(tokens, ref end) ?? ReadUnitAndNumber(tokens, ref end)
                ?? ReadUnitAndMore(tokens, ref end);
    }

    /// <summary>Finds the number a text ends with: 500 in "2 × 500" and 3 in "2-3".</summary>
    public decimal? FindLastNumber(string text)
    {
        if (ReadTokens(Fractions.WriteSigns(text)) is not { Count: > 0 } tokens)
            return null;

        var end = 0;
        if (ReadNumber(tokens, ref end) is { } number && end == tokens.Count)
            return number;

        return AmountTokenizer.FindRangeEnd(tokens[^1].Text) ?? Fractions.Find(tokens[^1].Text) ?? Numbers.Read(tokens[^1].Text);
    }

    /// <summary>Takes the unit off a range such as "2-3 kg". Any other description has none.</summary>
    public AmountParts SeparateRange(string text)
    {
        var (tokens, end) = (ReadTokens(text), 1);
        return tokens.Count > 1 && AmountTokenizer.IsRange(tokens[0].Text) && ReadUnit(tokens, ref end) is { } unit && end == tokens.Count
            ? new AmountParts(tokens[0].Text, unit)
            : new AmountParts(text, null);
    }

    /// <summary>Whether a number tells what the article behind it is like, as in "60 watt bulb" and "half price ham"; <paramref name="end"/> is the token behind the number.</summary>
    public bool IsProperty(List<AmountToken> tokens, int start, int end)
        => !IsTimes(tokens[end - 1]) && ((_properties.TryFind(tokens, ref end, out _) && end < tokens.Count) || (_properties.TryFind(tokens, ref start, out _) && start < tokens.Count));

    private Amount ReadAll(string text)
    {
        var tokens = ReadTokens(text);
        var end = 0;
        return ReadNumberOfUnits(tokens, ref end) is { } amount && end == tokens.Count ? amount : throw new ArgumentException($"'{text}' is no amount.", nameof(text));
    }

    /// <summary>Reads "sekilo" as 1 kg, and with something added to it "sekilo setengah" as 1.5 kg.</summary>
    private Amount? ReadContraction(List<AmountToken> tokens, ref int end)
        => _contractions.TryFind(tokens, ref end, out var amount) && amount is not null ? amount with { Value = amount.Value + ReadAddition(tokens, ref end) } : null;

    /// <summary>Reads "2-3 kg", which stays as it was typed.</summary>
    private Amount? ReadRange(List<AmountToken> tokens, ref int end)
    {
        if (end >= tokens.Count || !AmountTokenizer.IsRange(tokens[end].Text))
            return null;

        var start = end++;
        ReadUnit(tokens, ref end);
        return new Amount(null, string.Concat(tokens[start..end].Select((token, index) => index > 0 && token.IsApart ? ' ' + token.Text : token.Text)));
    }

    /// <summary>Reads the "x2" of "milk x2". Behind a number it is a size, as in "10 x 15".</summary>
    private Amount? ReadCount(List<AmountToken> tokens, ref int end)
    {
        if (end + 1 >= tokens.Count || !IsTimes(tokens[end]) || !IsNumeral(tokens[end + 1]) || IsBehindNumber(tokens, end))
            return null;
        if (Numbers.Read(tokens[end + 1].Text) is not { } count || !decimal.IsInteger(count))
            return null;

        end += 2;
        return new Amount(count, ReadUnit(tokens, ref end));
    }

    /// <summary>Reads "2 kg", "3x", "2 x 500 g", "half a pound" and "a pound and a half".</summary>
    private Amount? ReadNumberOfUnits(List<AmountToken> tokens, ref int end)
    {
        if (ReadNumber(tokens, ref end) is not { } value)
            return null;

        if (end < tokens.Count && IsTimes(tokens[end]))
        {
            end++;
            return new Amount(value, null, ReadSize(tokens, ref end));
        }

        var next = value < 1 && end < tokens.Count && IsConnector(tokens[end]) ? end + 1 : end;
        if (ReadUnit(tokens, ref next) is not { } unit)
            return new Amount(value, null);

        end = next;
        return new Amount(value + ReadAddition(tokens, ref end), unit);
    }

    /// <summary>Reads "kg 2" and "gr 500". Behind a container the number tells what it holds, as in "carton 10 eggs".</summary>
    private Amount? ReadUnitAndNumber(List<AmountToken> tokens, ref int end)
    {
        var next = end;
        if (end >= tokens.Count || tokens[end].Text.Length < MinLeadingUnitLength || IsBehindNumber(tokens, end) || ReadUnit(tokens, ref next) is not { } unit)
            return null;
        if (!(Measures.Contains(unit) || _counters.Contains(unit)) || next >= tokens.Count || !IsNumeral(tokens[next]) || ReadNumber(tokens, ref next) is not { } value)
            return null;

        end = next;
        return new Amount(value, unit);
    }

    /// <summary>Reads "kilo and a half", which means one and a half.</summary>
    private Amount? ReadUnitAndMore(List<AmountToken> tokens, ref int end)
    {
        var next = end + 1;
        if (end >= tokens.Count || FindSingleUnit(tokens[end]) is not { } unit || ReadAddition(tokens, ref next) is var addition && addition == 0)
            return null;

        end = next;
        return new Amount(1 + addition, unit.Id);
    }

    /// <summary>Reads the "500 g" of "2 x 500 g".</summary>
    private Amount? ReadSize(List<AmountToken> tokens, ref int end)
    {
        var next = end;
        if (ReadNumber(tokens, ref next) is not { } size || ReadUnit(tokens, ref next) is not { } unit)
            return null;

        end = next;
        return new Amount(size, unit);
    }

    /// <summary>Reads a number with the fraction that belongs to it, as in "1 ½", "a half" and "two and a half".</summary>
    private decimal? ReadNumber(List<AmountToken> tokens, ref int end)
    {
        var start = end;
        if (ReadPlainNumber(tokens, ref end) is not { } value)
            return null;

        var isArticle = value == 1 && !IsNumeral(tokens[start]);
        var next = end;
        if (isArticle && ReadPlainNumber(tokens, ref next) is < 1 and var part)
        {
            end = next;
            return part;
        }

        if (end < tokens.Count && decimal.IsInteger(value) && Fractions.Find(tokens[end].Text) is { } fraction)
        {
            end++;
            return value + fraction;
        }

        return value + ReadAddition(tokens, ref end);
    }

    /// <summary>Reads the name of a unit and returns its id, which is the word itself for a counter.</summary>
    private string? ReadUnit(List<AmountToken> tokens, ref int end) => _units.TryFind(tokens, ref end, out var unit) ? unit : null;

    private decimal ReadAddition(List<AmountToken> tokens, ref int end) => _additions.TryFind(tokens, ref end, out var addition) ? addition : 0;

    private decimal? ReadPlainNumber(List<AmountToken> tokens, ref int end)
    {
        if (end >= tokens.Count)
            return null;
        if (_numbers.TryFind(tokens, ref end, out var spelled))
            return spelled;
        if ((Fractions.Find(tokens[end].Text) ?? Numbers.Read(tokens[end].Text)) is not { } number)
            return null;

        end++;
        return number;
    }

    private static PhraseTable<string> CreateTable(IEnumerable<string> phrases, LanguageRules rules)
        => new(phrases.Select(phrase => KeyValuePair.Create(phrase, phrase)), rules.DistinguishesAccents);

    private static IEnumerable<KeyValuePair<string, string>> GetUnitNames(AmountRules amounts)
        => amounts.Units.SelectMany(unit => unit.Names.Select(name => KeyValuePair.Create(name, unit.Id))).Concat(amounts.Counters.Select(counter => KeyValuePair.Create(counter, counter)));

    private static bool IsTimes(AmountToken token) => _timesSigns.Contains(token.Text);

    private static bool IsNumeral(AmountToken token) => char.IsDigit(token.Text[0]) || Fractions.IsSign(token.Text[0]);

    private static bool IsBehindNumber(List<AmountToken> tokens, int index) => index > 0 && IsNumeral(tokens[index - 1]);
}
