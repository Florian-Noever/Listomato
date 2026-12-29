using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Matching;
using Listomato.Core.Data.Vocabulary;
using Listomato.Core.Service.VocabularyServ;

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
    private const double OwnWordBonus = 50;
    private const double HabitWeight = 25;
    private const double MissingLetterPenalty = 0.8;
    private const double SameAccentsBonus = 10;
    private const double WrongAccentsPenalty = 40;

    private readonly WordIndex _index;
    private readonly IVocabularyService _vocabulary;

    public SuggestionService(WordIndex index, IVocabularyService vocabulary)
    {
        _index = index;
        _vocabulary = vocabulary;
    }

    public IReadOnlyList<Suggestion> Suggest(string text, int count)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        var cleaned = TextFolding.Clean(text);
        if (cleaned.Length == 0)
            return [];

        List<string> spellings = [cleaned];
        var starts = _index.FindStarts(cleaned).ToList();
        if (starts.Count == 0)
        {
            spellings.AddRange(_index.GetOtherSpellings(cleaned));
            starts.AddRange(spellings.Skip(1).SelectMany(_index.FindStarts));
        }

        Candidate[] candidates = [.. FindOwnWords(TextFolding.Fold(cleaned)), .. starts.Select(CreateCandidate)];
        var best = Rank(candidates, count);
        if (cleaned.Length < MinTypoLength || best.Count == count)
            return best;

        return Rank(candidates.Concat(spellings.SelectMany(_index.FindStartsWithMistakes).Select(CreateCandidate)), count);
    }

    /// <summary>Puts words that start as typed first; only then come the ones that need a typing mistake.</summary>
    private static List<Suggestion> Rank(IEnumerable<Candidate> candidates, int count)
        => [.. candidates
            .OrderBy(candidate => candidate.HasMistakes)
            .ThenByDescending(candidate => candidate.Score)
            .DistinctBy(candidate => candidate.Identity)
            .Select(candidate => candidate.Suggestion)
            .Take(count)];

    /// <summary>Finds entries of the user that the catalogue does not have.</summary>
    private IEnumerable<Candidate> FindOwnWords(string text)
    {
        foreach (var word in _vocabulary.Words)
        {
            var folded = TextFolding.Fold(word.Name);
            var isStart = folded.StartsWith(text, StringComparison.Ordinal);
            if ((isStart || folded.Contains(' ' + text, StringComparison.Ordinal)) && _index.FindSpelling(TextFolding.Clean(word.Name)) is null)
                yield return new Candidate(new Suggestion(word.Name, null), word.Name, HasMistakes: false, (isStart ? FirstPartScore : LaterPartScore) + OwnWordBonus + GetHabitScore(word));
        }
    }

    private Candidate CreateCandidate(WordStart start)
        => new(new Suggestion(start.Word.Text, start.Word.Article), start.Word.Article, start.Mistakes > 0, GetScore(start) + GetHabitScore(_vocabulary.Find(start.Word.Text)));

    private double GetHabitScore(PersonalWord? word) => word is null ? 0 : HabitWeight * Math.Log2(1 + _vocabulary.GetHabit(word));

    private static double GetScore(WordStart start) => GetBaseScore(start) + GetWordScore(start.Word) + GetAccentScore(start.Accents) - start.MissingLetters * MissingLetterPenalty;

    private static double GetWordScore(CatalogWord word) => word.Use switch
    {
        WordUse.Preferred => word.Article.Popularity * PopularityWeight + PreferredWordBonus,
        WordUse.Usual => word.Article.Popularity * PopularityWeight,
        _ => 0,
    };

    private static double GetAccentScore(AccentFit accents) => accents switch
    {
        AccentFit.Same => SameAccentsBonus,
        AccentFit.Wrong => -WrongAccentsPenalty,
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
