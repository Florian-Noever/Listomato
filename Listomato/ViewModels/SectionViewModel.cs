using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Listomato.ViewModels;

/// <summary>A heading of the list with the items below it.</summary>
public sealed class SectionViewModel
{
    public string Name { get; }

    /// <summary>Takes all items of the section off the list; null when it has no button for that.</summary>
    public ICommand? ClearCommand { get; init; }

    public ObservableCollection<ItemViewModel> Items { get; } = [];

    public SectionViewModel(string name)
    {
        Name = name;
    }
}
