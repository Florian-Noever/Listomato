using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;
using Listomato.Data;
using Listomato.Extensions;
using Listomato.Service.IconServ;
using Listomato.Service.ItemRemovalServ;

namespace Listomato.ViewModels;

/// <summary>The items of the open list, sorted like the shop.</summary>
public sealed partial class ItemListViewModel : ObservableObject
{
    public AppTexts Texts { get; }

    /// <summary>The departments with something left to buy, and below them what is done.</summary>
    public ObservableCollection<SectionViewModel> Sections { get; } = [];

    public bool IsEmpty => Sections.Count == 0;

    /// <summary>Whether to explain how items are edited and deleted, which the user has not done yet.</summary>
    public bool ShowsItemActionsHint => !IsEmpty && !_settings.Current.KnowsItemActions;

    private readonly IShoppingListService _lists;
    private readonly IEntryService _entries;
    private readonly IAmountService _amounts;
    private readonly ILookService _looks;
    private readonly IIconService _icons;
    private readonly IItemRemovalService _removal;
    private readonly ISettingsService _settings;
    private readonly ItemEditorViewModel _editor;
    private readonly Dictionary<Department, SectionViewModel> _departments;
    private readonly SectionViewModel _done;
    private Dictionary<Guid, ItemViewModel> _items = [];

    public ItemListViewModel(
        IShoppingListService lists,
        IEntryService entries,
        IAmountService amounts,
        ILookService looks,
        IVocabularyService vocabulary,
        IIconService icons,
        IItemRemovalService removal,
        ISettingsService settings,
        ItemEditorViewModel editor,
        AppTexts texts)
    {
        _lists = lists;
        _entries = entries;
        _amounts = amounts;
        _looks = looks;
        _icons = icons;
        _removal = removal;
        _settings = settings;
        _editor = editor;
        Texts = texts;
        _departments = Texts.Departments.ToDictionary(department => department.Key, department => new SectionViewModel(department.Value));
        _done = new SectionViewModel(Texts.DoneSection) { ClearCommand = ClearDoneCommand };

        _lists.Changed += ShowItems;
        vocabulary.Changed += ShowItems;
        _settings.Changed += () => OnPropertyChanged(nameof(ShowsItemActionsHint));
        ShowItems();
    }

    [RelayCommand]
    private void Edit(ItemViewModel item)
    {
        _editor.Open(item);
        RememberItemActions();
    }

    [RelayCommand]
    private void Delete(ItemViewModel item)
    {
        _removal.Remove(item.Item.Id);
        RememberItemActions();
    }

    [RelayCommand]
    private void ClearDone() => _removal.RemoveChecked();

    private void RememberItemActions() => _settings.Update(settings => settings with { KnowsItemActions = true });

    private void ShowItems()
    {
        _items = _lists.Current.Items.Select(GetItem).ToDictionary(item => item.Item.Id);
        ItemViewModel[] open = [.. _items.Values.Where(item => !item.IsChecked)];
        ItemViewModel[] done = [.. _items.Values.Where(item => item.IsChecked)];

        List<SectionViewModel> sections = [.. open.GroupBy(item => item.Look.Department).OrderBy(department => department.Key).Select(department => Fill(_departments[department.Key], [.. department]))];
        if (done.Length > 0)
            sections.Add(Fill(_done, done));

        Sections.SyncWith(sections);
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ShowsItemActionsHint));
    }

    private static SectionViewModel Fill(SectionViewModel section, IReadOnlyList<ItemViewModel> items)
    {
        section.Items.SyncWith(items);
        return section;
    }

    private ItemViewModel GetItem(ShoppingItem item)
    {
        var look = _looks.GetLook(item.Name);
        if (!_items.TryGetValue(item.Id, out var known) || known.Name != item.Name || known.Item.Amount != item.Amount || known.Look != look)
            return new ItemViewModel(item, look, _icons.GetImage(look.Icon), item.Amount is null ? null : _amounts.Format(item.Amount), _entries);

        known.IsChecked = item.IsChecked;
        return known;
    }
}
