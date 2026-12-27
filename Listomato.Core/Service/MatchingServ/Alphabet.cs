namespace Listomato.Core.Service.MatchingServ;

/// <summary>Numbers the letters of a language, so that they can index small tables. Letters no word uses share one number.</summary>
internal sealed class Alphabet
{
    public const int Size = 64;
    public const byte Unknown = 0;

    private readonly Dictionary<char, byte> _numbers = [];

    public Alphabet(IEnumerable<string> words)
    {
        foreach (var letter in words.SelectMany(word => word).Distinct().Take(Size - 1))
            _numbers.Add(letter, (byte)(_numbers.Count + 1));
    }

    public byte[] Encode(string word) => [.. word.Select(letter => _numbers.GetValueOrDefault(letter, Unknown))];
}
