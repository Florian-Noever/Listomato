using System.Collections.ObjectModel;
using System.Globalization;

using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;
using Listomato.Data;
using Listomato.Extensions;
using Listomato.Service.IconServ;
using Listomato.Service.ItemRemovalServ;
using Listomato.Service.KeyboardServ;
using Listomato.Service.NotificationServ;

namespace Listomato.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private const int SuggestionCount = 6;
    private const int HabitCount = 10;
    private const string CountSeparator = " · ";

    public AppTexts Texts { get; }
    public ItemEditorViewModel Editor { get; }
    public string Title => _lists.Current.Name ?? Texts.ListName;

    /// <summary>The departments with something left to buy, and below them what is done.</summary>
    public ObservableCollection<SectionViewModel> Sections { get; } = [];

    /// <summary>What completes the typed text, or what the user usually buys while there is none.</summary>
    public ObservableCollection<SuggestionViewModel> Suggestions { get; } = [];

    /// <summary>Raised after an entry was added, with the item that stands for it, so that the view can bring it into sight.</summary>
    public event Action<ItemViewModel>? ItemAdded;

    /// <summary>Completes once the stored list is shown.</summary>
    public Task Initialization { get; }

    /// <summary>Whether the stored list is loaded, so that adding to it loses nothing.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial bool IsReady { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial string Input { get; set; } = "";

    [ObservableProperty]
    public partial string CountText { get; private set; } = "";

    public bool IsEmpty => IsReady && Sections.Count == 0;

    /// <summary>Whether to explain how items are edited and deleted, which the user has not done yet.</summary>
    public bool ShowsItemActionsHint => IsReady && Sections.Count > 0 && !_settings.Current.KnowsItemActions;

    private readonly IShoppingListService _lists;
    private readonly IEntryService _entries;
    private readonly IAmountService _amounts;
    private readonly ILookService _looks;
    private readonly IVocabularyService _vocabulary;
    private readonly ISuggestionService _suggestions;
    private readonly IIconService _icons;
    private readonly IKeyboardService _keyboard;
    private readonly INotificationService _notifications;
    private readonly IItemRemovalService _removal;
    private readonly ISettingsService _settings;
    private readonly Dictionary<Guid, ItemViewModel> _items = [];
    private readonly Dictionary<Department, SectionViewModel> _departments;
    private readonly SectionViewModel _done;

    public MainViewModel(
        IShoppingListService lists,
        IEntryService entries,
        IAmountService amounts,
        ILookService looks,
        IVocabularyService vocabulary,
        ISuggestionService suggestions,
        IIconService icons,
        IKeyboardService keyboard,
        INotificationService notifications,
        IItemRemovalService removal,
        ISettingsService settings,
        ItemEditorViewModel editor,
        AppTexts texts)
    {
        _lists = lists;
        _entries = entries;
        _amounts = amounts;
        _looks = looks;
        _vocabulary = vocabulary;
        _suggestions = suggestions;
        _icons = icons;
        _keyboard = keyboard;
        _notifications = notifications;
        _removal = removal;
        _settings = settings;
        Editor = editor;
        Texts = texts;
        _departments = Texts.Departments.ToDictionary(department => department.Key, department => new SectionViewModel(department.Value));
        _done = new SectionViewModel(Texts.DoneSection) { ClearCommand = ClearDoneCommand };

        _lists.Changed += ShowList;
        _vocabulary.Changed += ShowList;
        _settings.Changed += () => OnPropertyChanged(nameof(ShowsItemActionsHint));
        Initialization = InitializeAsync();
    }

    private bool CanAdd => IsReady && !string.IsNullOrWhiteSpace(Input);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add() => AddEntry(Input);

    [RelayCommand]
    private void AddSuggestion(SuggestionViewModel suggestion) => AddEntry(suggestion.Text);

    [RelayCommand]
    private void Edit(ItemViewModel item)
    {
        Editor.Open(item);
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

    partial void OnInputChanged(string value) => ShowSuggestions();

    private async Task InitializeAsync()
    {
        await _settings.LoadAsync();
        await _vocabulary.LoadAsync();
        await _lists.LoadAsync();
        IsReady = true;
        ShowList();
    }

    private void AddEntry(string text)
    {
        var result = _entries.Add(text);
        _keyboard.FinishWord();
        Input = "";
        Report(result);
    }

    private void Report(EntryResult result)
    {
        var item = _items[result.Added.Item.Id];
        if (result.Typed is { } typed)
            _notifications.Show(string.Format(CultureInfo.CurrentCulture, Texts.Corrected, typed.Name, item.Name), Texts.Undo, () => Report(_entries.KeepSpelling(result)));
        else if (result.Added.Outcome == AddOutcome.AmountChanged)
            _notifications.Show(string.Format(CultureInfo.CurrentCulture, Texts.AmountChanged, item.Name, item.AmountText), Texts.Undo, () => _lists.Revert(result.Added));
        else if (result.Added.Outcome == AddOutcome.AlreadyListed)
            _notifications.Show(string.Format(CultureInfo.CurrentCulture, Texts.AlreadyListed, item.Name));

        ItemAdded?.Invoke(item);
    }

    private void ShowSuggestions() => Suggestions.SyncWith([.. string.IsNullOrWhiteSpace(Input) ? SuggestHabits() : SuggestCompletions()]);

    private IEnumerable<SuggestionViewModel> SuggestHabits()
        => _vocabulary.GetHabits().Where(word => !_lists.IsOpen(word.Name)).Take(HabitCount).Select(word => CreateSuggestion(word.Name, null));

    private IEnumerable<SuggestionViewModel> SuggestCompletions()
    {
        var typed = _amounts.SplitUnfinished(Input);
        return _suggestions.Suggest(typed.Name, SuggestionCount).Select(suggestion => CreateSuggestion(suggestion.Name, typed.Amount));
    }

    private SuggestionViewModel CreateSuggestion(string name, Amount? amount)
        => new(name, amount is null ? name : $"{_amounts.Format(amount)} {name}", GetIcon(_looks.GetLook(name)), _lists.IsOpen(name));

    private void RememberItemActions() => _settings.Update(settings => settings with { KnowsItemActions = true });

    private void ShowList()
    {
        var items = _lists.Current.Items.Select(GetItem).ToList();
        var open = items.Where(item => !item.IsChecked).ToList();
        var done = items.Where(item => item.IsChecked).ToList();

        List<SectionViewModel> sections = [.. open.GroupBy(item => item.Look.Department).OrderBy(department => department.Key).Select(department => Fill(_departments[department.Key], [.. department]))];
        if (done.Count > 0)
            sections.Add(Fill(_done, done));

        Sections.SyncWith(sections);
        ShowSuggestions();
        CountText = GetCountText(open.Count, done.Count);
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ShowsItemActionsHint));
        OnPropertyChanged(nameof(Title));
    }

    private static SectionViewModel Fill(SectionViewModel section, IReadOnlyList<ItemViewModel> items)
    {
        section.Items.SyncWith(items);
        return section;
    }

    private ItemViewModel GetItem(ShoppingItem item)
    {
        var look = _looks.GetLook(item.Name);
        if (_items.TryGetValue(item.Id, out var known) && known.Name == item.Name && known.Item.Amount == item.Amount && known.Look == look)
        {
            known.IsChecked = item.IsChecked;
            return known;
        }

        return _items[item.Id] = new ItemViewModel(item, look, GetIcon(look), item.Amount is null ? null : _amounts.Format(item.Amount), _entries);
    }

    private IImage? GetIcon(ItemLook look) => look.Icon is null ? null : _icons.GetImage(look.Icon);

    private string GetCountText(int open, int done)
    {
        var openText = string.Format(CultureInfo.CurrentCulture, Texts.OpenCount, open);
        return done == 0 ? openText : openText + CountSeparator + string.Format(CultureInfo.CurrentCulture, Texts.DoneCount, done);
    }
}
