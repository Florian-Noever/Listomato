using System.Globalization;
using System.Text;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>
/// Brings texts into the forms they are compared in. The tables are own ones, as .NET knows neither accents nor other forms of letters
/// in the browser, where the app runs without culture data.
/// </summary>
internal static class TextFolding
{
    private const char FirstWideLetter = '\uFF01';
    private const char LastWideLetter = '\uFF5E';
    private const int WideLetterOffset = FirstWideLetter - '!';

    private const char FirstKatakana = '\u30A1';
    private const char LastKatakana = '\u30F6';
    private const int KatakanaOffset = 'ア' - 'あ';

    private const char FirstIndicLetter = '\u0900';
    private const char LastThaiLetter = '\u0EFF';

    private const string Quotes = "'’‘`´\"“”";

    /// <summary>Signs that are part of a word but often left out: the dots below Indic letters, the line that stretches Arabic words, and the Ukrainian and Hebrew apostrophes.</summary>
    private const string OptionalSigns = "\u093C\u09BC\u0640\u02BC\u05F3\u05F4";

    /// <summary>Letters by the simpler one people write instead. A letter with two accents comes to its plain form in two steps.</summary>
    private static readonly Dictionary<char, char> _simplerLetters = CreateSimplerLetters(
    [
        ('a', "àáâãäåāăąảạ"), ('â', "ấầẩẫậ"), ('ă', "ắằẳẵặ"), ('c', "çćĉċč"), ('d', "ďđð"), ('e', "èéêëēĕėęěẻẽẹ"), ('ê', "ếềểễệ"), ('g', "ĝğġģ"), ('h', "ĥħ"),
        ('i', "ìíîïĩīĭįıỉị"), ('j', "ĵ"), ('k', "ķ"), ('l', "ĺļľŀł"), ('n', "ñńņňŋ"), ('o', "òóôõöøōŏőơỏọ"), ('ô', "ốồổỗộ"), ('ơ', "ớờởỡợ"), ('r', "ŕŗř"),
        ('s', "śŝşšș"), ('t', "ţťŧț"), ('u', "ùúûüũūŭůűųưủụ"), ('ư', "ứừửữự"), ('w', "ŵẁẃẅ"), ('y', "ýÿŷỳỵỷỹ"), ('z', "źżž"),
        ('α', "ά"), ('ε', "έ"), ('η', "ή"), ('ι', "ίϊΐ"), ('ο', "ό"), ('σ', "ς"), ('υ', "ύϋΰ"), ('ω', "ώ"),
        ('е', "ё"), ('г', "ґ"),
        ('ا', "أإآٱ"), ('ه', "ة"), ('و', "ؤ"), ('ي', "ىئی"), ('ك', "ک"),
        ('כ', "ך"), ('מ', "ם"), ('נ', "ן"), ('פ', "ף"), ('צ', "ץ"),
        ('\u0902', "\u0901"), ('\u0915', "\u0958"), ('\u0916', "\u0959"), ('\u0917', "\u095A"), ('\u091C', "\u095B"), ('\u0921', "\u095C"), ('\u0922', "\u095D"), ('\u092B', "\u095E"),
        ('\u09A1', "\u09DC"), ('\u09A2', "\u09DD"), ('\u09AF', "\u09DF"),
    ]);

    /// <summary>Writes a text in lower case, with the digits 0 to 9, and with a single space for everything between words.</summary>
    public static string Clean(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var cleaned = new StringBuilder(text.Length);
        foreach (var character in text)
            AppendClean(cleaned, character);
        return cleaned.ToString().TrimEnd();
    }

    /// <summary>Brings together what people mix up in a cleaned text: letters with and without accents, both kinds of kana, and Korean syllables that are not complete yet.</summary>
    public static string Simplify(string cleaned)
    {
        if (cleaned.All(char.IsAscii))
            return cleaned;

        var simplified = new StringBuilder(cleaned.Length);
        foreach (var character in cleaned)
            AppendSimplified(simplified, character);
        return simplified.ToString();
    }

    /// <summary>Cleans and simplifies a text.</summary>
    public static string Fold(string text) => Simplify(Clean(text));

    /// <summary>Drops one accent of a letter; null when it has none.</summary>
    public static char? DropAccent(char letter) => _simplerLetters.TryGetValue(letter, out var simpler) ? simpler : null;

    /// <summary>Whether a character is a sign Indic languages and Thai write vowels and tones with, which are no accents.</summary>
    public static bool IsVowelSign(char character)
        => character is >= FirstIndicLetter and <= LastThaiLetter
            && char.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    private static void AppendClean(StringBuilder cleaned, char character)
    {
        if (character is >= FirstWideLetter and <= LastWideLetter)
            character = (char)(character - WideLetterOffset);

        if (char.IsAsciiLetterOrDigit(character))
            cleaned.Append(char.ToLowerInvariant(character));
        else if (IsLeftOut(cleaned, character))
            return;
        else if (char.IsDigit(character))
            cleaned.Append((char)('0' + CharUnicodeInfo.GetDecimalDigitValue(character)));
        else if (char.IsLetter(character) || IsVowelSign(character))
            cleaned.Append(character == 'İ' ? 'i' : char.ToLowerInvariant(character));
        else if (cleaned.Length > 0 && cleaned[^1] != ' ')
            cleaned.Append(' ');
    }

    /// <summary>Whether a character only adds to the one before it, such as a separate accent or the apostrophe in "м'ясо".</summary>
    private static bool IsLeftOut(StringBuilder cleaned, char character)
        => OptionalSigns.Contains(character)
            || char.GetUnicodeCategory(character) is UnicodeCategory.Format or UnicodeCategory.EnclosingMark
            || (char.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark && !IsVowelSign(character))
            || (Quotes.Contains(character) && cleaned.Length > 0 && Script.JoinsAtQuotes(cleaned[^1]));

    private static void AppendSimplified(StringBuilder simplified, char character)
    {
        if (char.IsAscii(character))
            simplified.Append(character);
        else if (character == 'ß')
            simplified.Append("ss");
        else if (character == 'æ')
            simplified.Append("ae");
        else if (character == 'œ')
            simplified.Append("oe");
        else if (character is >= FirstKatakana and <= LastKatakana)
            simplified.Append((char)(character - KatakanaOffset));
        else if (Hangul.IsSyllable(character))
            Hangul.AppendLetters(simplified, character);
        else
            simplified.Append(DropAccents(character));
    }

    private static char DropAccents(char letter)
    {
        while (DropAccent(letter) is { } simpler)
            letter = simpler;
        return letter;
    }

    private static Dictionary<char, char> CreateSimplerLetters((char Simpler, string Letters)[] groups)
        => groups.SelectMany(group => group.Letters.Select(letter => (letter, group.Simpler))).ToDictionary(pair => pair.letter, pair => pair.Simpler);
}
