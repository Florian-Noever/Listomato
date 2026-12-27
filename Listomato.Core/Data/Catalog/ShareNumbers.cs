namespace Listomato.Core.Data.Catalog;

/// <summary>The articles and units that share links hold as numbers, which are their places in these lists. Links in use depend on them, so they never change.</summary>
public sealed record ShareNumbers(IReadOnlyList<string> Articles, IReadOnlyList<string> Units);
