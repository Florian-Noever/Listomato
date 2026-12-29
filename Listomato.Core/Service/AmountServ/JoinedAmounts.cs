using Listomato.Core.Data.Catalog;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Cuts tokens that write an amount and a name together, such as "两瓶牛奶" and the "개우유" of "2개우유".</summary>
internal sealed class JoinedAmounts
{
    private readonly string[] _numbers;
    private readonly string[] _units;
    private readonly string[] _measures;
    private readonly string[] _additions;
    private readonly string[] _inexact;
    private readonly HashSet<string> _names;

    /// <param name="rules">How the language writes amounts.</param>
    /// <param name="names">Names that are never cut, as "千张" is no "千" with the unit "张".</param>
    public JoinedAmounts(AmountRules rules, IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(names);

        _numbers = SortByLength(rules.Numbers.Keys);
        _units = SortByLength(rules.Units.SelectMany(unit => unit.Names).Concat(rules.Counters));
        _measures = SortByLength(rules.Units.Where(unit => Measures.Contains(unit.Id)).SelectMany(unit => unit.Names));
        _additions = SortByLength(rules.Additions.Keys);
        _inexact = SortByLength(rules.Inexact);
        _names = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
    }

    public List<AmountToken> Cut(List<AmountToken> tokens)
        => [.. tokens.SelectMany((token, index) => Cut(token, index > 0 ? tokens[index - 1] : null, index < tokens.Count - 1 ? tokens[index + 1] : null))];

    private IEnumerable<AmountToken> Cut(AmountToken token, AmountToken? before, AmountToken? after)
    {
        if (IsNumber(token))
            return [token];
        if (IsNumber(before))
            return CutStart(token, start: 0) ?? [token];
        if (IsNumber(after))
            return CutMeasure(token);

        return (before is null && FindStart(_numbers, token.Text) is { } first ? CutStart(token, first.Length) : null)
            ?? (after is null ? CutEnd(token) ?? CutInexact(token) : null)
            ?? [token];
    }

    private static bool IsNumber(AmountToken? token) => token is { } some && (char.IsDigit(some.Text[0]) || Fractions.IsSign(some.Text[0]));

    /// <summary>Cuts off the unit that starts behind a number, and what is added to it, as in "斤半牛肉".</summary>
    private IEnumerable<AmountToken>? CutStart(AmountToken token, int start)
    {
        if (FindStart(_units, token.Text[start..]) is not { } unit)
            return null;

        var end = start + unit.Length;
        var isInName = StartsWithName(token.Text, minLength: start == 0 ? end + 1 : end);
        return isInName ? null : CutAt(token, start, end, end + MeasureAddition(token.Text[end..]));
    }

    /// <summary>Measures what is added to the unit in front of the text. The "半" of "半熟芝士" is not, as it belongs to a name.</summary>
    private int MeasureAddition(string text) => FindStart(_additions, text) is { } addition && !StartsWithName(text, addition.Length + 1) ? addition.Length : 0;

    /// <summary>Cuts off a unit in front of a number, as in "醤油大さじ2".</summary>
    private IEnumerable<AmountToken> CutMeasure(AmountToken token) => FindEnd(_measures, token.Text) is { } measure ? CutAt(token, token.Text.Length - measure.Length) : [token];

    /// <summary>Cuts off an amount at the end. Its number can be missing when something is added, as "a kilo and a half" can be written without the "a".</summary>
    private IEnumerable<AmountToken>? CutEnd(AmountToken token)
    {
        var addition = FindEnd(_additions, token.Text);
        var end = token.Text.Length - (addition?.Length ?? 0);
        if (FindEnd(_units, token.Text[..end]) is not { } unit)
            return null;

        var start = end - unit.Length;
        var number = FindEnd(_numbers, token.Text[..start]);
        var cut = start - (number?.Length ?? 0);
        return (number is null && addition is null) || EndsWithName(token.Text, token.Text.Length - cut) ? null : CutAt(token, cut, start, end);
    }

    /// <summary>Cuts off the "少々" of "塩少々", which is a little.</summary>
    private IEnumerable<AmountToken>? CutInexact(AmountToken token)
        => FindEnd(_inexact, token.Text) is { } phrase && !EndsWithName(token.Text, phrase.Length) ? CutAt(token, token.Text.Length - phrase.Length) : null;

    private bool StartsWithName(string text, int minLength) => Enumerable.Range(minLength, Math.Max(0, text.Length - minLength + 1)).Any(length => _names.Contains(text[..length]));

    private bool EndsWithName(string text, int minLength) => Enumerable.Range(minLength, text.Length - minLength + 1).Any(length => _names.Contains(text[^length..]));

    private static IEnumerable<AmountToken> CutAt(AmountToken token, params int[] positions)
    {
        var start = 0;
        foreach (var end in positions.Append(token.Text.Length))
        {
            if (end > start)
                yield return new AmountToken(token.Text[start..end], token.Start + start, token.IsApart || start > 0);
            start = end;
        }
    }

    private static string? FindStart(string[] names, string text)
        => names.FirstOrDefault(name => text.StartsWith(name, StringComparison.OrdinalIgnoreCase) && !IsWithinWord(text, name.Length));

    private static string? FindEnd(string[] names, string text)
        => names.FirstOrDefault(name => text.EndsWith(name, StringComparison.OrdinalIgnoreCase) && !IsWithinWord(text, text.Length - name.Length));

    /// <summary>Whether a cut would go through a Latin word, such as behind the "g" of "grape", or through a syllable.</summary>
    private static bool IsWithinWord(string text, int position)
        => position > 0 && position < text.Length && ((Script.IsLatin(text[position - 1]) && Script.IsLatin(text[position])) || TextFolding.IsVowelSign(text[position]));

    private static string[] SortByLength(IEnumerable<string> names) => [.. names.Distinct().OrderByDescending(name => name.Length)];
}
