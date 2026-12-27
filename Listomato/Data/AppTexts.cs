using Listomato.Core.Data.Catalog;

namespace Listomato.Data;

/// <summary>Everything the app says in one language.</summary>
public sealed record AppTexts
{
    /// <summary>What a list without a name of its own is called.</summary>
    public required string ListName { get; init; }

    public required string OpenCount { get; init; }
    public required string DoneCount { get; init; }
    public required string DoneSection { get; init; }
    public required string EmptyList { get; init; }
    public required string AddHint { get; init; }
    public required string Add { get; init; }
    public required string AlreadyListed { get; init; }
    public required string AmountChanged { get; init; }
    public required string Corrected { get; init; }
    public required string ItemActionsHint { get; init; }
    public required string ClearDone { get; init; }
    public required string ItemRemoved { get; init; }
    public required string ItemsRemoved { get; init; }
    public required string Undo { get; init; }
    public required string EditItem { get; init; }
    public required string ItemName { get; init; }
    public required string ItemAmount { get; init; }
    public required string ItemDepartment { get; init; }
    public required string ChooseIcon { get; init; }
    public required string SearchIcon { get; init; }
    public required string AutomaticIcon { get; init; }
    public required string Back { get; init; }
    public required string Save { get; init; }
    public required string Delete { get; init; }
    public required IReadOnlyDictionary<Department, string> Departments { get; init; }
}
