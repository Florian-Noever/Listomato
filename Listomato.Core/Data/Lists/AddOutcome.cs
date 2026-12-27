namespace Listomato.Core.Data.Lists;

/// <summary>What became of an entry that was added to the list.</summary>
public enum AddOutcome
{
    /// <summary>The list has a new item.</summary>
    Added,

    /// <summary>The item was done already and is to be bought again.</summary>
    Reopened,

    /// <summary>The item is on the list already, which stays as it is.</summary>
    AlreadyListed,

    /// <summary>The item is on the list already, and its amount grew by the added one.</summary>
    AmountChanged,
}
