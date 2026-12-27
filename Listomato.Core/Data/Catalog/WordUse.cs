namespace Listomato.Core.Data.Catalog;

/// <summary>How common a word is for its article, from the most to the least usual.</summary>
public enum WordUse
{
    /// <summary>The usual word, of which each article has one.</summary>
    Preferred,

    /// <summary>Another usual word or form, such as the singular.</summary>
    Usual,

    /// <summary>A rarer kind, a brand or a regional word. It is recognized, but suggested after the others.</summary>
    Rare,
}
