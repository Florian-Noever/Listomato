using Listomato.Core.Data.Catalog;

namespace Listomato.ViewModels;

/// <summary>A department the user can choose for an item, with its name in the language of the app.</summary>
public sealed record DepartmentChoice(Department Value, string Name);
