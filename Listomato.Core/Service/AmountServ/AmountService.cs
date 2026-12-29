using System.Globalization;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Matching;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

internal sealed class AmountService : IAmountService
{
    private const string NumberFormat = "0.###";
    private const string ListSeparator = " + ";
    private const int MaxBareCount = 99;
    private const int MinContainerLength = 3;
    private const int SmallUnitsPerLargeUnit = 1000;
    private const int ClearPopularityLead = 4;

    private static readonly char[] _signsBeforeAmount = [.. " (（,،、，:：·・-–—="];
    private static readonly Dictionary<string, string> _largeUnits = new() { ["g"] = "kg", ["ml"] = "l" };

    public IReadOnlyList<string> Units { get; }

    private readonly IArticleMatcher _matcher;
    private readonly AmountReader _reader;
    private readonly Dictionary<string, AmountUnit> _units;
    private readonly string _decimalSeparator;
    private readonly PluralRule _pluralRule;
    private readonly string _unitSeparator;

    public AmountService(LanguagePack language, IArticleMatcher matcher)
    {
        _matcher = matcher;
        _reader = new AmountReader(language);
        _units = language.Amounts.Units.ToDictionary(unit => unit.Id);
        _decimalSeparator = language.Amounts.DecimalSeparator;
        _pluralRule = language.Amounts.PluralRule;
        _unitSeparator = language.Amounts.SeparatesUnits ? " " : "";
        Units = [.. language.Amounts.Units.Where(unit => !unit.IsForeign && _reader.FindUnit(unit.One) == unit.Id).Select(unit => unit.Id)];
    }

    public ParsedEntry Split(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var text = Fractions.WriteSigns(entry.Trim());
        var tokens = _reader.ReadTokens(text);
        if (!tokens.Exists(token => Fractions.Find(token.Text) is not null) && _matcher.Match(text) is { Kind: MatchKind.Spelling })
            return new ParsedEntry(text, null);

        var splitAtEnd = SplitEnd(text, tokens);
        if (splitAtEnd is not null && _matcher.Match(splitAtEnd.Name) is { Kind: MatchKind.Spelling })
            return splitAtEnd;

        var split = SplitStart(text, tokens);
        return SplitBeforeUnit(text, tokens, split?.Name) ?? split ?? SplitContainer(text, tokens, IsKnown) ?? splitAtEnd ?? SplitLastContainer(text, tokens) ?? new ParsedEntry(text, null);
    }

    public ParsedEntry SplitUnfinished(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var text = Fractions.WriteSigns(entry.Trim());
        var tokens = _reader.ReadTokens(text);
        return SplitStart(text, tokens) ?? SplitContainer(text, tokens, static _ => true) ?? new ParsedEntry(text, null);
    }

    public Amount? Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var tokens = _reader.ReadTokens(Fractions.WriteSigns(text));
        if (tokens.Count == 0)
            return null;

        return _reader.Read(tokens, 0, out var end) is { } amount && end == tokens.Count ? amount : new Amount(null, text.Trim());
    }

    public string Format(Amount amount)
    {
        ArgumentNullException.ThrowIfNull(amount);

        return amount switch
        {
            { Value: null } => amount.Unit ?? "",
            { Value: { } value, Size: { } size } => $"{FormatNumber(value)} {AmountTokenizer.Times} {Format(size)}",
            { Value: { } value, Unit: { } unit } => FormatUnits(value, unit),
            { Value: { } value } => Fractions.FindSign(value) ?? FormatNumber(value) + AmountTokenizer.Times,
        };
    }

    public bool EndsWithNumber(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return _reader.FindLastNumber(text) is not null;
    }

    public string GetUnitName(string unit, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unit);
        ArgumentNullException.ThrowIfNull(text);

        var form = string.IsNullOrWhiteSpace(text) ? PluralForm.One : _reader.FindLastNumber(text) is { } number ? Plurals.GetForm(_pluralRule, number) : PluralForm.Many;
        return _units.GetValueOrDefault(unit)?.GetName(form) ?? unit;
    }

    public AmountParts Separate(Amount amount)
    {
        ArgumentNullException.ThrowIfNull(amount);

        return amount switch
        {
            { Value: { } value, Size: { } size } when Separate(size) is var parts => parts with { Text = $"{FormatNumber(value)} {AmountTokenizer.Times} {parts.Text}" },
            { Value: { } value } => new AmountParts(FormatNumber(value), amount.Unit),
            _ => _reader.SeparateRange(amount.Unit ?? ""),
        };
    }

    public Amount? Combine(AmountParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        var amount = Parse(parts.Text);
        if (parts.Unit is not { } unit || (amount is not null && Separate(amount).Unit is not null))
            return amount;

        return amount switch
        {
            null => new Amount(1, unit),
            { Value: not null, Size: null } => amount with { Unit = unit },
            _ => Parse(Join(parts.Text.Trim(), GetUnitName(unit, parts.Text), unit)),
        };
    }

    public Amount Add(Amount first, Amount second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        if (first == second && first.Value is null)
            return first;
        if (first.Unit != second.Unit)
            (first, second) = (Enlarge(first, second.Unit), Enlarge(second, first.Unit));

        return first.Unit == second.Unit && first.Size == second.Size && first.Value + second.Value is { } sum
            ? first with { Value = sum }
            : new Amount(null, Format(first) + ListSeparator + Format(second));
    }

    /// <summary>Turns a small unit into the large one it is part of, when that is the wanted one.</summary>
    private static Amount Enlarge(Amount amount, string? wanted)
        => amount.Unit is not null && wanted is not null && _largeUnits.GetValueOrDefault(amount.Unit) == wanted ? new Amount(amount.Value / SmallUnitsPerLargeUnit, wanted) : amount;

    private bool IsKnown(string name) => _matcher.Match(name) is { Kind: < MatchKind.Typo };

    private string FormatUnits(decimal value, string unit)
        => Join(FormatNumber(value), _units.GetValueOrDefault(unit)?.GetName(Plurals.GetForm(_pluralRule, value)) ?? unit, unit);

    private string Join(string number, string name, string unit)
        => _units.GetValueOrDefault(unit) is { PrecedesNumber: true } ? name + _unitSeparator + number : number + _unitSeparator + name;

    private string FormatNumber(decimal value) => value.ToString(NumberFormat, CultureInfo.InvariantCulture).Replace(".", _decimalSeparator, StringComparison.Ordinal);

    /// <summary>Reads "2 kg Kartoffeln". A number written as a word counts, too, but "eine Gurke" is just a cucumber.</summary>
    private ParsedEntry? SplitStart(string text, List<AmountToken> tokens)
    {
        if (ReadAmount(tokens, 0, out var end) is not { } amount)
            return null;

        while (end < tokens.Count && _reader.IsConnector(tokens[end]))
            end++;

        return end < tokens.Count && tokens[end].IsApart && StartsName(text, tokens, end) ? CreateEntry(text[tokens[end].Start..], amount, tokens) : null;
    }

    /// <summary>Reads an amount, unless its number belongs to a name, as in "9V battery", "3.5 % milk" and "60 watt bulb".</summary>
    private Amount? ReadAmount(List<AmountToken> tokens, int start, out int end)
    {
        var amount = _reader.Read(tokens, start, out end);
        var isBareNumber = amount is { Value: not null, Unit: null, Size: null };
        return isBareNumber && end < tokens.Count && (!tokens[end].IsApart || !char.IsLetterOrDigit(tokens[end].Text[0]) || _reader.IsProperty(tokens, start, end)) ? null : amount;
    }

    /// <summary>Whether a name can start at the token. Behind an amount, one with a number is rarely more than another amount.</summary>
    private bool StartsName(string text, List<AmountToken> tokens, int start)
        => char.IsLetter(tokens[start].Text[0])
            || (char.IsDigit(tokens[start].Text[0]) && (ReadAmount(tokens, start, out _) is null || _matcher.Match(text[tokens[start].Start..]) is { Kind: MatchKind.Spelling }));

    /// <summary>Reads "2 can openers" and "6 rolls", where the name of a unit belongs to what is wanted.</summary>
    private ParsedEntry? SplitBeforeUnit(string text, List<AmountToken> tokens, string? nameBehindUnit)
    {
        if (_reader.ReadNumberOfUnit(tokens, out var start) is not { } count || !tokens[start].IsApart)
            return null;

        var name = text[tokens[start].Start..];
        if (_matcher.Match(name) is not { Kind: <= MatchKind.Stem } match)
            return null;

        var belongsTogether = nameBehindUnit is null
            || ((_reader.IsConnector(tokens[start + 1]) || StartAlike(match.Word.Text, name)) && !IsMeantRather(nameBehindUnit, match.Word));
        return belongsTogether ? CreateEntry(name, new Amount(count, null), tokens) : null;
    }

    /// <summary>
    /// Whether what stands behind a unit is wanted and not both together: "2 cans of corn" are corn, even if the catalogue knows "can of corn",
    /// and "3 botol susu" are bottles of milk, although "Botol susu" is a baby bottle. Something in the same department is a kind of it instead.
    /// </summary>
    private bool IsMeantRather(string name, CatalogWord together)
    {
        if (_matcher.Match(name) is not { Kind: MatchKind.Spelling } match)
            return false;

        var article = match.Word.Article;
        return article.Id == together.Article.Id
            ? together.Use != WordUse.Preferred
            : article.Department != together.Article.Department && article.Popularity - together.Article.Popularity >= ClearPopularityLead;
    }

    private static ParsedEntry CreateEntry(string name, Amount amount, List<AmountToken> tokens)
        => new(name, amount == new Amount(1, null) && !char.IsDigit(tokens[0].Text[0]) ? null : amount);

    /// <summary>Reads "Dose Mais", which means one, when something wanted follows. Languages with a word like "of" need it: a "can opener" is no can.</summary>
    private ParsedEntry? SplitContainer(string text, List<AmountToken> tokens, Func<string, bool> isWanted)
    {
        if (tokens.Count < 2 || tokens[0].Text.Length < MinContainerLength || _reader.FindSingleUnit(tokens[0]) is not { } unit)
            return null;

        var hasConnector = _reader.IsConnector(tokens[1]);
        var start = hasConnector ? 2 : 1;
        if (start == tokens.Count || (_reader.NeedsConnector && !hasConnector))
            return null;

        var name = text[tokens[start].Start..];
        return isWanted(name) ? new ParsedEntry(name, new Amount(1, unit.Id)) : null;
    }

    /// <summary>Reads "Kartoffeln 2 kg" and "Milch 3x". A number alone counts only behind something known, and not behind a letter as in "Vitamin B 12".</summary>
    private ParsedEntry? SplitEnd(string text, List<AmountToken> tokens)
    {
        for (var start = 1; start < tokens.Count; start++)
        {
            var name = text[..tokens[start].Start].TrimEnd(_signsBeforeAmount);
            if (name.Length == 0 || !tokens[start].IsApart || _reader.Read(tokens, start, out var end) is not { } amount || end != tokens.Count)
                continue;

            var isBareNumber = end - start == 1 && (amount.Unit is null || AmountTokenizer.IsRange(amount.Unit));
            if (!isBareNumber || ((amount.Value is not { } value || IsCount(value)) && !IsLatinLetter(tokens[start - 1]) && _matcher.Match(name) is { Kind: <= MatchKind.Stem }))
                return new ParsedEntry(name, amount);
        }

        return null;
    }

    /// <summary>Reads "Nudeln Packung", which means one like "Packung Nudeln".</summary>
    private ParsedEntry? SplitLastContainer(string text, List<AmountToken> tokens)
    {
        if (tokens.Count < 2 || _reader.NeedsConnector || tokens[^1] is not { IsApart: true, Text.Length: >= MinContainerLength } last || _reader.FindSingleUnit(last) is not { } unit)
            return null;

        var name = text[..last.Start].TrimEnd(_signsBeforeAmount);
        return _matcher.Match(name) is { Kind: <= MatchKind.Stem } ? new ParsedEntry(name, new Amount(1, unit.Id)) : null;
    }

    private static bool IsLatinLetter(AmountToken token) => token.Text is [var letter] && Script.IsLatin(letter);

    private static bool StartAlike(string word, string name) => TextFolding.Fold(word).Split(' ')[0] == TextFolding.Fold(name).Split(' ')[0];

    private static bool IsCount(decimal value) => (value is >= 1 and <= MaxBareCount && decimal.IsInteger(value)) || Fractions.FindSign(value) is not null;
}
