using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

internal sealed class SuggestionService : ISuggestionService
{
    private const int MinTypoLength = 3;

    private const double FirstPartScore = 100;
    private const double LaterPartScore = 45;
    private const double TypoScore = 62;
    private const double TypoInFirstLetterScore = 35;
    private const double MistakePenalty = 30;
    private const double PopularityWeight = 10;
    private const double PreferredWordBonus = 15;
    private const double MissingLetterPenalty = 0.8;

    private readonly WordIndex _index;

    public SuggestionService(WordIndex index)
    {
        _index = index;
    }

    public IReadOnlyList<CatalogWord> Suggest(string text, int count)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        var folded = TextFolding.Fold(text);
        if (folded.Length == 0)
            return [];

        List<string> spellings = [folded];
        var starts = _index.FindStarts(folded).ToList();
        if (starts.Count == 0 && _index.Respell(folded) is { } respelled)
        {
            spellings.Add(respelled);
            starts.AddRange(_index.FindStarts(respelled));
        }

        var best = Rank(starts, count);
        if (folded.Length < MinTypoLength || best.Count == count)
            return best;

        return Rank(starts.Concat(spellings.SelectMany(_index.FindStartsWithMistakes)), count);
    }

    /// <summary>Puts words that start as typed first; only then come the ones that need a typing mistake.</summary>
    private static List<CatalogWord> Rank(IEnumerable<WordStart> starts, int count)
        => [.. starts
            .OrderBy(start => start.Mistakes > 0)
            .ThenByDescending(GetScore)
            .Select(start => start.Word)
            .DistinctBy(word => word.Article.Id)
            .Take(count)];

    private static double GetScore(WordStart start) => GetBaseScore(start) + GetWordScore(start.Word) - start.MissingLetters * MissingLetterPenalty;

    private static double GetWordScore(CatalogWord word) => word.Use switch
    {
        WordUse.Preferred => word.Article.Popularity * PopularityWeight + PreferredWordBonus,
        WordUse.Usual => word.Article.Popularity * PopularityWeight,
        _ => 0,
    };

    private static double GetBaseScore(WordStart start) => start switch
    {
        { Mistakes: 0, IsFirstPart: true } => FirstPartScore,
        { Mistakes: 0 } => LaterPartScore,
        { HasSameFirstLetter: true } => TypoScore - (start.Mistakes - 1) * MistakePenalty,
        _ => TypoInFirstLetterScore - (start.Mistakes - 1) * MistakePenalty,
    };
}
