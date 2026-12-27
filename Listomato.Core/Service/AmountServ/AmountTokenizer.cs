namespace Listomato.Core.Service.AmountServ;

/// <summary>Cuts entries at spaces and brackets, and between numbers and letters, so that "500g" has two tokens.</summary>
internal static class AmountTokenizer
{
    public const string Times = "×";

    private const string Brackets = "()";
    private const char Hyphen = '-';

    public static List<AmountToken> Read(string text)
    {
        List<AmountToken> tokens = [];
        var isApart = true;
        for (var start = 0; start < text.Length;)
        {
            if (IsGap(text[start]))
            {
                isApart = true;
                start++;
                continue;
            }

            var end = start + 1;
            while (end < text.Length && !IsGap(text[end]) && BelongTogether(text, end))
                end++;

            tokens.Add(new AmountToken(DropFullStop(text[start..end]), start, isApart));
            isApart = false;
            start = end;
        }

        return tokens.FindAll(token => token.Text.Length > 0);
    }

    private static bool IsGap(char character) => char.IsWhiteSpace(character) || Brackets.Contains(character);

    /// <summary>Whether a character belongs to the same number or word as the one before it.</summary>
    private static bool BelongTogether(string text, int index)
    {
        var (before, current) = (text[index - 1], text[index]);
        if (char.IsDigit(before) && IsSeparator(current))
            return index + 1 < text.Length && char.IsDigit(text[index + 1]);
        if (char.IsDigit(before) || IsSeparator(before))
            return !char.IsLetter(current) && current.ToString() != Times;

        return !char.IsDigit(current) || before == Hyphen;
    }

    private static bool IsSeparator(char character) => character is ',' or '.';

    /// <summary>Drops the full stop of abbreviations such as "Pck.".</summary>
    private static string DropFullStop(string token) => token.TrimEnd('.');
}
