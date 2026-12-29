namespace Listomato.Core.Service.MatchingServ;

/// <summary>
/// Numbers the letters of a language, so that they can index small tables. Letters no word uses share one number, as do Chinese characters,
/// which nobody mistypes for each other letter by letter.
/// </summary>
internal sealed class Alphabet
{
    public const int Size = 128;
    public const byte Unknown = 0;

    private readonly Dictionary<char, byte> _numbers = [];

    public Alphabet(IEnumerable<string> words)
    {
        foreach (var word in words)
            foreach (var letter in word)
                if (_numbers.Count < Size - 1 && !Script.IsHan(letter))
                    _numbers.TryAdd(letter, (byte)(_numbers.Count + 1));
    }

    public byte[] Encode(string word) => [.. word.Select(letter => _numbers.GetValueOrDefault(letter, Unknown))];
}
