using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>A word of the catalogue that starts, or has a part that starts, like what was typed.</summary>
/// <param name="Word">The word that was found.</param>
/// <param name="MissingLetters">How many letters are still to be typed.</param>
/// <param name="IsFirstPart">Whether the word itself starts like the text, not one of its later parts.</param>
/// <param name="Mistakes">The typing mistakes in the text.</param>
/// <param name="HasSameFirstLetter">Whether at least the first letter was typed right.</param>
/// <param name="Accents">How the accents that were typed go with the word.</param>
/// <param name="IsLongerForm">Whether it is a rare word that only adds to a usual one of its article, such as "Brotlaib" to "Brot".</param>
internal readonly record struct WordStart(
    CatalogWord Word,
    int MissingLetters,
    bool IsFirstPart = true,
    int Mistakes = 0,
    bool HasSameFirstLetter = true,
    AccentFit Accents = AccentFit.Open,
    bool IsLongerForm = false);
