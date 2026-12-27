using System.Collections.ObjectModel;

namespace Listomato.ViewModels;

/// <summary>A heading of the list with the items below it.</summary>
public sealed class SectionViewModel
{
    public string Name { get; }
    public ObservableCollection<ItemViewModel> Items { get; } = [];

    public SectionViewModel(string name)
    {
        Name = name;
    }
}
