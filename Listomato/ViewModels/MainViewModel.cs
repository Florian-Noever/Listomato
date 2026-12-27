using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;
using Listomato.Extensions;
using Listomato.Repository.TextRepo;
using Listomato.Service.IconServ;
using Listomato.Service.KeyboardServ;

namespace Listomato.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private const int SuggestionCount = 6;
    private const string CountSeparator = " · ";

    public AppTexts Texts { get; }
    public string Title => _lists.Current.Name ?? Texts.ListName;

    /// <summary>The departments with something left to buy, and below them what is done.</summary>
    public ObservableCollection<SectionViewModel> Sections { get; } = [];

    public ObservableCollection<SuggestionViewModel> Suggestions { get; } = [];

    /// <summary>Completes once the stored list is shown.</summary>
    public Task Initialization { get; }

    /// <summary>Whether the stored list is loaded, so that adding to it loses nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial bool IsReady { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial string Input { get; set; } = "";

    [ObservableProperty]
    public partial string CountText { get; private set; } = "";

    public bool IsEmpty => IsReady && Sections.Count == 0;

    private readonly IShoppingListService _lists;
    private readonly IArticleMatcher _matcher;
    private readonly ISuggestionService _suggestions;
    private readonly IIconService _icons;
    private readonly IKeyboardService _keyboard;
    private readonly Dictionary<Guid, ItemViewModel> _items = [];
    private readonly Dictionary<Department, SectionViewModel> _departments;
    private readonly SectionViewModel _done;

    public MainViewModel(IShoppingListService lists, IArticleMatcher matcher, ISuggestionService suggestions, IIconService icons, IKeyboardService keyboard, ILanguageService language, ITextRepository texts)
    {
        _lists = lists;
        _matcher = matcher;
        _suggestions = suggestions;
        _icons = icons;
        _keyboard = keyboard;
        Texts = texts.Load(language.Code);
        _departments = Texts.Departments.ToDictionary(department => department.Key, department => new SectionViewModel(department.Value));
        _done = new SectionViewModel(Texts.DoneSection);

        _lists.Changed += ShowList;
        Initialization = InitializeAsync();
    }

    private bool CanAdd => IsReady && !string.IsNullOrWhiteSpace(Input);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add() => AddItem(Input);

    [RelayCommand]
    private void AddSuggestion(SuggestionViewModel suggestion) => AddItem(suggestion.Name);

    partial void OnInputChanged(string value)
        => Suggestions.SyncWith([.. _suggestions.Suggest(value, SuggestionCount).Select(word => new SuggestionViewModel(word.Text, _icons.GetImage(word.Article.Icon)))]);

    private async Task InitializeAsync()
    {
        await _lists.LoadAsync();
        ShowList();
        IsReady = true;
    }

    private void AddItem(string text)
    {
        _lists.Add(text);
        _keyboard.FinishWord();
        Input = "";
    }

    private void ShowList()
    {
        var items = _lists.Current.Items.Select(GetItem).ToList();
        var open = items.Where(item => !item.IsChecked).ToList();
        var done = items.Where(item => item.IsChecked).ToList();

        List<SectionViewModel> sections = [.. open.GroupBy(item => item.Department).OrderBy(department => department.Key).Select(department => Fill(_departments[department.Key], [.. department]))];
        if (done.Count > 0)
            sections.Add(Fill(_done, done));

        Sections.SyncWith(sections);
        CountText = GetCountText(open.Count, done.Count);
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(Title));
    }

    private static SectionViewModel Fill(SectionViewModel section, IReadOnlyList<ItemViewModel> items)
    {
        section.Items.SyncWith(items);
        return section;
    }

    private ItemViewModel GetItem(ShoppingItem item)
    {
        if (_items.TryGetValue(item.Id, out var known))
            return known;

        var article = _matcher.Match(item.Name)?.Word.Article;
        return _items[item.Id] = new ItemViewModel(item, article?.Department ?? Department.Other, article is null ? null : _icons.GetImage(article.Icon), _lists);
    }

    private string GetCountText(int open, int done)
    {
        var openText = string.Format(CultureInfo.CurrentCulture, Texts.OpenCount, open);
        return done == 0 ? openText : openText + CountSeparator + string.Format(CultureInfo.CurrentCulture, Texts.DoneCount, done);
    }
}
