using System.Globalization;
using System.Text;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>Brings words into the form they are compared in: lower case, without accents, and with single spaces for everything else.</summary>
internal static class TextFolding
{
    private const string Accented = "àáâãäåāăąçćčďđèéêëēęěğìíîïīıłñńňòóôõöøōőřśşšťţùúûüūůűýÿźżž";
    private const string Plain = "aaaaaaaaacccddeeeeeeegiiiiiilnnnoooooooorsssttuuuuuuuyyzzz";

    public static string Fold(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var folded = new StringBuilder(text.Length);
        foreach (var character in text)
            Append(folded, char.ToLowerInvariant(character));
        return folded.ToString().TrimEnd();
    }

    private static void Append(StringBuilder folded, char character)
    {
        if (character == 'ß')
            folded.Append("ss");
        else if (character == 'æ')
            folded.Append("ae");
        else if (character == 'œ')
            folded.Append("oe");
        else if (Accented.IndexOf(character) is >= 0 and var index)
            folded.Append(Plain[index]);
        else if (char.IsLetterOrDigit(character))
            folded.Append(character);
        else if (folded.Length > 0 && folded[^1] != ' ' && !IsCombinedAccent(character))
            folded.Append(' ');
    }

    /// <summary>Whether the character is the accent of the letter before it, as some devices write "ä" as "a" followed by two dots.</summary>
    private static bool IsCombinedAccent(char character) => char.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark;
}
