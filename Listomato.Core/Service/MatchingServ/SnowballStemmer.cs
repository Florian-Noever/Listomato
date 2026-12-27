using Snowball;

namespace Listomato.Core.Service.MatchingServ;

internal sealed class SnowballStemmer : IStemmer
{
    private readonly Stemmer _stemmer;

    public SnowballStemmer(string algorithm)
    {
        _stemmer = algorithm switch
        {
            "english" => new EnglishStemmer(),
            "german" => new GermanStemmer(),
            _ => throw new ArgumentException($"There is no Snowball stemmer named '{algorithm}'.", nameof(algorithm)),
        };
    }

    public string Stem(string word) => _stemmer.Stem(word);
}
