using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Matching;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Service.MatchingServ;

internal sealed class CorrectionService : ICorrectionService
{
    private const int MinLength = 5;

    private readonly WordIndex _index;
    private readonly IArticleMatcher _matcher;
    private readonly IVocabularyService _vocabulary;

    public CorrectionService(WordIndex index, IArticleMatcher matcher, IVocabularyService vocabulary)
    {
        _index = index;
        _matcher = matcher;
        _vocabulary = vocabulary;
    }

    public string? Correct(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (!IsMistaken(name))
            return null;
        if (FindMeant(name) is { } meant)
            return meant.Text;

        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var corrected = words.Select(CorrectPart).ToArray();
        return corrected.SequenceEqual(words) ? null : string.Join(' ', corrected);
    }

    private bool IsMistaken(string text) => _vocabulary.Find(text) is null && _matcher.Match(text) is { Kind: MatchKind.Typo };

    private string CorrectPart(string word)
    {
        if (!IsMistaken(word) || FindMeant(word) is not { } meant)
            return word;

        return char.IsLower(word[0]) && !_index.Rules.CapitalizesNouns ? StartInLowerCase(meant.Text) : meant.Text;
    }

    /// <summary>Writes the capital letters at the start small, of which "IJsbergsla" and "WC-papier" have two.</summary>
    private string StartInLowerCase(string word)
    {
        var capitals = word.TakeWhile(char.IsUpper).Count();
        return string.Concat(word[..capitals].Select(ToLower)) + word[capitals..];
    }

    private char ToLower(char letter) => _index.Rules.SmallLetters.TryGetValue(letter, out var small) ? small : char.ToLowerInvariant(letter);

    private CatalogWord? FindMeant(string text)
    {
        var cleaned = TextFolding.Clean(text);
        if (_index.FindMisspelling(cleaned) is { } meant)
            return meant;
        if (cleaned.Length < MinLength)
            return null;

        return _index.FindOnlyMeant(cleaned) ?? (_index.Respell(cleaned) is { } respelled ? _index.FindOnlyMeant(respelled) : null);
    }
}
