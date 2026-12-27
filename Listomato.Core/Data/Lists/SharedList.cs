namespace Listomato.Core.Data.Lists;

/// <summary>A list that someone has sent.</summary>
/// <param name="Name">The name they gave it; null when it has none.</param>
/// <param name="Entries">What is to be bought.</param>
public sealed record SharedList(string? Name, IReadOnlyList<ParsedEntry> Entries);
