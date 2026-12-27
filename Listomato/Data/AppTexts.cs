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
    public required IReadOnlyDictionary<Department, string> Departments { get; init; }
}
