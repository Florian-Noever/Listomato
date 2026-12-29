namespace Listomato.Core.Service.MatchingServ;

/// <summary>Tells what the letters of different scripts have in common and what not.</summary>
internal static class Script
{
    private const int CharacterWeight = 3;
    private const int KanaWeight = 2;

    public static bool IsHan(char character) => character is >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF' or '々';

    public static bool IsKana(char character) => character is >= '\u3041' and <= '\u30FF';

    public static bool IsLatin(char character) => char.IsLetter(character) && character is < '\u0250' or >= '\u1E00' and <= '\u1EFF';

    /// <summary>Returns where the last Chinese character or kana of a text ends, which is 0 when it has none.</summary>
    public static int FindEndOfEastAsian(string text)
    {
        var end = text.Length;
        while (end > 0 && !IsHan(text[end - 1]) && !IsKana(text[end - 1]))
            end--;
        return end;
    }

    /// <summary>Whether a quote behind the letter is no more than an apostrophe within the word, as in "м'ясо" and "ק"ג".</summary>
    public static bool JoinsAtQuotes(char letter) => letter is >= '\u0400' and <= '\u05FF';

    /// <summary>How long a word is in Latin letters, as one Chinese character or Korean syllable says as much as several of them.</summary>
    public static int Measure(ReadOnlySpan<char> text)
    {
        var length = 0;
        foreach (var character in text)
            length += IsHan(character) || Hangul.IsSyllable(character) ? CharacterWeight : IsKana(character) ? KanaWeight : 1;
        return length;
    }
}
