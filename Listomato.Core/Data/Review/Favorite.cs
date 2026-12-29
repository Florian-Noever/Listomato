namespace Listomato.Core.Data.Review;

/// <summary>Something that was bought often in a year.</summary>
/// <param name="Name">Its usual word, or the name the user gave it.</param>
/// <param name="Icon">The name of its symbol; null when it has none.</param>
/// <param name="Count">How often it was bought.</param>
public sealed record Favorite(string Name, string? Icon, int Count);
