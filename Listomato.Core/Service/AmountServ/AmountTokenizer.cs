using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Service.AmountServ;

/// <summary>Cuts entries at spaces and brackets, behind the apostrophe of "d'eau", and between numbers and letters, so that "500g" has two tokens.</summary>
internal static class AmountTokenizer
{
    public const string Times = "×";

    private const string Brackets = "()（）";
    private const string Apostrophes = "'’";
    private const string Dashes = "-–—~～〜";

    public static List<AmountToken> Read(string text)
    {
        List<AmountToken> tokens = [];
        for (var start = 0; start < text.Length;)
        {
            if (IsGap(text[start]))
            {
                start++;
                continue;
            }

            var end = start + 1;
            while (end < text.Length && !IsGap(text[end]) && BelongTogether(text, end))
                end++;

            tokens.Add(new AmountToken(DropFullStop(text[start..end]), start, IsApart(text, start)));
            start = end;
        }

        return tokens.FindAll(token => token.Text.Length > 0);
    }

    /// <summary>Whether the token stands for something between two numbers, such as "2-3".</summary>
    public static bool IsRange(string token) => token.Split([.. Dashes]) is [var from, var to] && Numbers.Read(from) is not null && Numbers.Read(to) is not null;

    private static bool IsGap(char character) => char.IsWhiteSpace(character) || Brackets.Contains(character);

    /// <summary>Whether what starts here is no part of what is in front of it. Only behind a Latin letter a number can belong to a name, as in "B12".</summary>
    private static bool IsApart(string text, int start)
        => start == 0 || IsGap(text[start - 1]) || Apostrophes.Contains(text[start - 1]) || (IsLetter(text[start - 1]) && !Script.IsLatin(text[start - 1]));

    /// <summary>Whether a character belongs to the same number or word as the one before it.</summary>
    private static bool BelongTogether(string text, int index)
    {
        var (before, current) = (text[index - 1], text[index]);
        if (Fractions.IsSign(before) || (Fractions.IsSign(current) && char.IsDigit(before)))
            return false;
        if (char.IsDigit(before) && Numbers.IsSeparator(current))
            return index + 1 < text.Length && char.IsDigit(text[index + 1]);
        if (char.IsDigit(before) || Numbers.IsSeparator(before))
            return !char.IsLetter(current) && current.ToString() != Times;

        return !Apostrophes.Contains(before) && (!char.IsDigit(current) || Dashes.Contains(before));
    }

    private static bool IsLetter(char character) => char.IsLetter(character) || char.IsSurrogate(character) || TextFolding.IsVowelSign(character);

    /// <summary>Drops the full stop of abbreviations such as "Pck.".</summary>
    private static string DropFullStop(string token) => token.TrimEnd('.');
}
