namespace Listomato.Core.Service.MatchingServ;

/// <summary>How the accents of a typed text go with those of a word that has the same letters otherwise, from the worst to the best.</summary>
internal enum AccentFit
{
    /// <summary>The text has an accent the word does not have, as "sửa" does for "sữa".</summary>
    Wrong,

    /// <summary>The text leaves out accents of the word, or has none to compare.</summary>
    Open,

    /// <summary>All accents are the same.</summary>
    Same,
}
