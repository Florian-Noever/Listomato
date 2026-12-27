namespace Listomato.Core.Data.Catalog;

/// <summary>How the list shows an item.</summary>
/// <param name="Icon">The name of its symbol; null when the item was not recognized.</param>
/// <param name="Department">The department it is listed under.</param>
public sealed record ItemLook(string? Icon, Department Department);
