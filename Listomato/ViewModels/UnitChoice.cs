using CommunityToolkit.Mvvm.ComponentModel;

namespace Listomato.ViewModels;

/// <summary>A unit to choose for an amount.</summary>
public sealed partial class UnitChoice : ObservableObject
{
    /// <summary>The id of the unit; null for none.</summary>
    public string? Id { get; }

    /// <summary>What it is called behind the number in front of it.</summary>
    [ObservableProperty]
    public partial string Name { get; set; }

    public UnitChoice(string? id, string name)
    {
        Id = id;
        Name = name;
    }
}
