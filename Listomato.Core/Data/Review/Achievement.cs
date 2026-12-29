namespace Listomato.Core.Data.Review;

/// <summary>Something that can be reached within a year of shopping.</summary>
/// <param name="Id">The name of the achievement in the catalogue, such as "early-bird".</param>
/// <param name="Icon">The name of its symbol.</param>
/// <param name="Goal">How much of what it counts is needed.</param>
public sealed record Achievement(string Id, string Icon, int Goal);
