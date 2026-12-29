using CommunityToolkit.Mvvm.ComponentModel;

using Listomato.Service.SheetServ;

namespace Listomato.ViewModels;

/// <summary>The open list with its header above and the text box for new entries below. Everything else opens in front of it, mostly as a sheet.</summary>
public sealed class MainViewModel : ObservableObject
{
    public HeaderViewModel Header { get; }
    public ItemListViewModel List { get; }
    public EntryViewModel Entry { get; }
    public ISheetService Sheets { get; }
    public StoryViewModel Story { get; }

    private readonly ImportViewModel _import;

    public MainViewModel(HeaderViewModel header, ItemListViewModel list, EntryViewModel entry, ImportViewModel import, ISheetService sheets, StoryViewModel story)
    {
        _import = import;
        Header = header;
        List = list;
        Entry = entry;
        Sheets = sheets;
        Story = story;
    }

    /// <summary>Shows a list that came from another app or with a link, so that the user can take it over.</summary>
    public void Receive(string text) => _import.Open(text);
}
