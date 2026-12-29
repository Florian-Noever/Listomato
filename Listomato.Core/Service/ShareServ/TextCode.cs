namespace Listomato.Core.Service.ShareServ;

/// <summary>Writes texts of any script, each with the code that takes the fewest bits for it.</summary>
internal sealed class TextCode
{
    private const int NumberBits = 4;

    private readonly LetterCode[] _codes;

    public TextCode(IEnumerable<IReadOnlyList<string>> letterCodes)
    {
        _codes = [.. letterCodes.Select(charactersByBits => new LetterCode(charactersByBits))];
    }

    public void Write(BitWriter writer, string text)
    {
        var (number, code) = _codes.Index().MinBy(code => code.Item.Measure(text));
        writer.Write(number, NumberBits);
        code.Write(writer, text);
    }

    public string Read(BitReader reader)
    {
        var number = reader.Read(NumberBits);
        return number < _codes.Length ? _codes[number].Read(reader) : throw new InvalidDataException($"There is no letter code {number}.");
    }
}
