namespace Listomato.Core.Data.Lists;

/// <summary>What became of something the user typed.</summary>
/// <param name="Added">What the list did with it.</param>
/// <param name="Typed">The entry as it was typed when a mistake in it was corrected; otherwise null.</param>
public sealed record EntryResult(AddResult Added, ParsedEntry? Typed);
