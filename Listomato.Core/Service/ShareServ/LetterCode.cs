using System.Text;

namespace Listomato.Core.Service.ShareServ;

/// <summary>Writes text with few bits for the frequent letters of a script. It is a canonical Huffman code, which its characters by their number of bits define.</summary>
internal sealed class LetterCode
{
    private const char End = '\0';
    private const char SwitchCase = '\u0001';
    private const char Other = '\u0002';
    private const int OtherBits = 16;

    private readonly IReadOnlyList<string> _charactersByBits;
    private readonly Dictionary<char, (int Code, int Bits)> _codes;

    /// <param name="charactersByBits">The characters by the number of bits they take, among them the signs for the end, a change of case and a character that is not in the code.</param>
    public LetterCode(IReadOnlyList<string> charactersByBits)
    {
        _charactersByBits = charactersByBits;
        _codes = CreateCodes(charactersByBits);
    }

    /// <summary>How many bits the text takes.</summary>
    public int Measure(string text) => GetSigns(text).Sum(sign => _codes[sign].Bits + (sign == Other ? OtherBits : 0));

    public void Write(BitWriter writer, string text)
    {
        var position = 0;
        foreach (var sign in GetSigns(text))
        {
            var (code, bits) = _codes[sign];
            writer.Write(code, bits);
            if (sign == SwitchCase)
                continue;
            if (sign == Other)
                writer.Write(text[position], OtherBits);
            position++;
        }
    }

    public string Read(BitReader reader)
    {
        var text = new StringBuilder();
        while (true)
        {
            var sign = ReadSign(reader);
            if (sign == End)
                return text.ToString();

            var isUpper = text.Length == 0;
            if (sign == SwitchCase)
            {
                isUpper = !isUpper;
                sign = ReadSign(reader);
            }

            if (sign == Other)
                text.Append((char)reader.Read(OtherBits));
            else
                text.Append(isUpper ? char.ToUpperInvariant(sign) : sign);
        }
    }

    /// <summary>Lists what is written for a text. It is expected to start with a capital letter and to go on in lower case; other letters take a sign in front.</summary>
    private IEnumerable<char> GetSigns(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var lower = char.ToLowerInvariant(text[i]);
            var upper = char.ToUpperInvariant(lower);
            var isEitherCase = text[i] == lower || text[i] == upper;
            if (!isEitherCase || !_codes.ContainsKey(lower) || lower is End or SwitchCase or Other)
            {
                yield return Other;
                continue;
            }

            if (text[i] != (i == 0 ? upper : lower))
                yield return SwitchCase;
            yield return lower;
        }

        yield return End;
    }

    private char ReadSign(BitReader reader)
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

    private static Dictionary<char, (int Code, int Bits)> CreateCodes(IReadOnlyList<string> charactersByBits)
    {
        var codes = new Dictionary<char, (int, int)>();
        var code = 0;
        for (var bits = 1; bits < charactersByBits.Count; bits++)
        {
            foreach (var character in charactersByBits[bits])
                codes[character] = (code++, bits);
            code <<= 1;
        }

        return codes;
    }
}
