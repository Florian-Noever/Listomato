using Listomato.Core.Data.Catalog;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Cuts tokens that write an amount and a name together, such as "两瓶牛奶" and the "개우유" of "2개우유".</summary>
internal sealed class JoinedAmounts
{
    private readonly string[] _numbers;
    private readonly string[] _units;
    private readonly string[] _additions;

    public JoinedAmounts(AmountRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        _numbers = SortByLength(rules.Numbers.Keys);
        _units = SortByLength(rules.Units.SelectMany(unit => unit.Names).Concat(rules.Counters));
        _additions = SortByLength(rules.Additions.Keys);
    }

    public List<AmountToken> Cut(List<AmountToken> tokens) => [.. tokens.SelectMany((token, index) => Cut(token, index > 0 ? tokens[index - 1] : null, index == tokens.Count - 1))];

    private IEnumerable<AmountToken> Cut(AmountToken token, AmountToken? before, bool isLast)
    {
        if (char.IsDigit(token.Text[0]))
            return [token];
        if (before is { } number && char.IsDigit(number.Text[0]))
            return CutStart(token, start: 0) ?? [token];

        return (before is null && FindStart(_numbers, token.Text) is { } first ? CutStart(token, first.Length) : null)
            ?? (isLast ? CutEnd(token) : null)
            ?? [token];
    }

    /// <summary>Cuts off the unit that starts behind a number, and what is added to it, as in "斤半牛肉".</summary>
    private IEnumerable<AmountToken>? CutStart(AmountToken token, int start)
    {
        if (FindStart(_units, token.Text[start..]) is not { } unit)
            return null;

        var end = start + unit.Length;
        return CutAt(token, start, end, end + (FindStart(_additions, token.Text[end..])?.Length ?? 0));
    }

    /// <summary>Cuts off an amount at the end. Its number can be missing when something is added, as "a kilo and a half" can be written without the "a".</summary>
    private IEnumerable<AmountToken>? CutEnd(AmountToken token)
    {
        var addition = FindEnd(_additions, token.Text);
        var end = token.Text.Length - (addition?.Length ?? 0);
        if (FindEnd(_units, token.Text[..end]) is not { } unit)
            return null;

        var start = end - unit.Length;
        var number = FindEnd(_numbers, token.Text[..start]);
        return number is null && addition is null ? null : CutAt(token, start - (number?.Length ?? 0), start, end);
    }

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
