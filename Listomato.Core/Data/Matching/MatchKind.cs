namespace Listomato.Core.Data.Matching;

/// <summary>How an entry was recognized, from the most to the least certain.</summary>
public enum MatchKind
{
    /// <summary>The entry is in the catalogue, apart from case, accents and punctuation.</summary>
    Spelling,

    /// <summary>Another form of the entry is in the catalogue, such as its plural.</summary>
    Stem,

    /// <summary>The entry holds a word of the catalogue next to others, as "reife Tomaten" does.</summary>
    Part,

    /// <summary>A word of the entry puts two of the catalogue together and means the last one, as "Tomatensuppen" does.</summary>
    Compound,

    /// <summary>A word of the entry ends with one of the catalogue after something unknown, as "Partytomaten" does with "Tomaten", but also "getrocknete" with "Knete".</summary>
    UncertainCompound,

    /// <summary>The entry is close to a word of the catalogue, as with a typing mistake.</summary>
    Typo,
}
