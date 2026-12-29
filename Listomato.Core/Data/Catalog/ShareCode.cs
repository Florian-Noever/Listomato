namespace Listomato.Core.Data.Catalog;

/// <summary>What share links are written with. Links in use depend on it, so it never changes.</summary>
/// <param name="Numbers">The articles and units that go in as numbers.</param>
/// <param name="LetterCodes">The characters of each script by the number of bits they take in a text.</param>
public sealed record ShareCode(ShareNumbers Numbers, IReadOnlyList<string[]> LetterCodes);
