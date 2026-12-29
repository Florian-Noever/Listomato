namespace Listomato.Core.Service.MatchingServ;

/// <summary>Compares the accents of cleaned texts.</summary>
internal static class Accents
{
    /// <summary>Compares what was typed with the start of a word that folds to the same letters.</summary>
    public static AccentFit Compare(string typed, string word)
    {
        var fit = AccentFit.Same;
        for (var i = 0; i < Math.Min(typed.Length, word.Length); i++)
        {
            if (typed[i] == word[i])
                continue;
            if (!HaveSamePlainLetter(typed[i], word[i]))
                return AccentFit.Open;
            if (!IsSimplerForm(typed[i], word[i]))
                return AccentFit.Wrong;

            fit = AccentFit.Open;
        }

        return fit;
    }

    private static bool HaveSamePlainLetter(char first, char second) => GetForms(first).Last() == GetForms(second).Last();

    private static bool IsSimplerForm(char typed, char letter) => GetForms(letter).Contains(typed);

    /// <summary>Lists a letter with fewer and fewer accents, such as "ứ", "ư" and "u".</summary>
    private static IEnumerable<char> GetForms(char letter)
    {
        for (char? form = letter; form is not null; form = TextFolding.DropAccent(form.Value))
            yield return form.Value;
    }
}
