using System.Text;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>
/// Takes Korean syllables apart into the letters they are typed with. Only so "톰", which is on the way to "토마", starts like "토마토".
/// </summary>
internal static class Hangul
{
    private const char FirstSyllable = '\uAC00';
    private const char LastSyllable = '\uD7A3';

    private const string Initials = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";

    private static readonly string[] _vowels = ["ㅏ", "ㅐ", "ㅑ", "ㅒ", "ㅓ", "ㅔ", "ㅕ", "ㅖ", "ㅗ", "ㅗㅏ", "ㅗㅐ", "ㅗㅣ", "ㅛ", "ㅜ", "ㅜㅓ", "ㅜㅔ", "ㅜㅣ", "ㅠ", "ㅡ", "ㅡㅣ", "ㅣ"];

    private static readonly string[] _finals =
    [
        "", "ㄱ", "ㄲ", "ㄱㅅ", "ㄴ", "ㄴㅈ", "ㄴㅎ", "ㄷ", "ㄹ", "ㄹㄱ", "ㄹㅁ", "ㄹㅂ", "ㄹㅅ", "ㄹㅌ", "ㄹㅍ", "ㄹㅎ", "ㅁ", "ㅂ", "ㅂㅅ", "ㅅ", "ㅆ", "ㅇ", "ㅈ", "ㅊ", "ㅋ", "ㅌ", "ㅍ", "ㅎ",
    ];

    public static bool IsSyllable(char character) => character is >= FirstSyllable and <= LastSyllable;

    public static void AppendLetters(StringBuilder letters, char syllable)
    {
        var index = syllable - FirstSyllable;
        letters
            .Append(Initials[index / (_vowels.Length * _finals.Length)])
            .Append(_vowels[index / _finals.Length % _vowels.Length])
            .Append(_finals[index % _finals.Length]);
    }
}
