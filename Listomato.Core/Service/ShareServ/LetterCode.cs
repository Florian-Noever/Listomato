using System.Text;

namespace Listomato.Core.Service.ShareServ;

/// <summary>
/// Writes text with few bits for the letters that are frequent in shopping lists, about five per letter in all. It is a canonical
/// Huffman code made from the German and English words of the catalogue. Links in use depend on it, so it never changes.
/// </summary>
internal static class LetterCode
{
    private const char End = '\0';
    private const char SwitchCase = '\u0001';
    private const char Other = '\u0002';
    private const int OtherBits = 16;

    /// <summary>The characters by the number of bits they take.</summary>
    private static readonly string[] _charactersByBits =
    [
        "", "", "", "e", $"ailnrst{End}", "bchkmopu", " dfg", $"wzü{SwitchCase}", "vyäö", "-jß", "qx", "%,0135", $"!&'()+./246789:?×èé{Other}",
    ];

    private static readonly Dictionary<char, (int Code, int Bits)> _codes = CreateCodes();

    public static void Write(BitWriter writer, string text)
    {
        var isUpperExpected = true;
        foreach (var character in text)
        {
            WriteCharacter(writer, character, isUpperExpected);
            isUpperExpected = false;
        }

        WriteCode(writer, End);
    }

    public static string Read(BitReader reader)
    {
        var text = new StringBuilder();
        while (true)
        {
            var character = ReadCode(reader);
            if (character == End)
                return text.ToString();

            var isUpper = text.Length == 0;
            if (character == SwitchCase)
            {
                isUpper = !isUpper;
                character = ReadCode(reader);
            }

            if (character == Other)
                text.Append((char)reader.Read(OtherBits));
            else
                text.Append(isUpper ? char.ToUpperInvariant(character) : character);
        }
    }

    /// <summary>A text is expected to start with a capital letter and to go on in lower case; other letters take a sign in front.</summary>
    private static void WriteCharacter(BitWriter writer, char character, bool isUpperExpected)
    {
        var lower = char.ToLowerInvariant(character);
        if (!_codes.ContainsKey(lower) || lower is End or SwitchCase or Other)
        {
            WriteCode(writer, Other);
            writer.Write(character, OtherBits);
            return;
        }

        if (character != (isUpperExpected ? char.ToUpperInvariant(lower) : lower))
            WriteCode(writer, SwitchCase);
        WriteCode(writer, lower);
    }

    private static void WriteCode(BitWriter writer, char character)
    {
        var (code, bits) = _codes[character];
        writer.Write(code, bits);
    }

    private static char ReadCode(BitReader reader)
    {
        var code = 0;
        var first = 0;
        foreach (var characters in _charactersByBits.Skip(1))
        {
            code = code << 1 | (reader.ReadBit() ? 1 : 0);
            if (code - first < characters.Length)
                return characters[code - first];

            first = first + characters.Length << 1;
        }

        throw new InvalidDataException("The data holds an unknown letter.");
    }

    private static Dictionary<char, (int Code, int Bits)> CreateCodes()
    {
        var codes = new Dictionary<char, (int, int)>();
        var code = 0;
        for (var bits = 1; bits < _charactersByBits.Length; bits++)
        {
            foreach (var character in _charactersByBits[bits])
                codes[character] = (code++, bits);
            code <<= 1;
        }

        return codes;
    }
}
