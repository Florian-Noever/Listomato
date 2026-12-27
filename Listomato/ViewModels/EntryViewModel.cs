using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;
using Listomato.Data;
using Listomato.Extensions;
using Listomato.Service.IconServ;
using Listomato.Service.KeyboardServ;
using Listomato.Service.NotificationServ;

namespace Listomato.ViewModels;

/// <summary>Takes what the user types and suggests how to complete it.</summary>
public sealed partial class EntryViewModel : ObservableObject
{
    public AppTexts Texts { get; }

    /// <summary>What completes the typed text, or what the user usually buys while there is none.</summary>
    public ObservableCollection<SuggestionViewModel> Suggestions { get; } = [];

    /// <summary>Raised after an entry was added, with the id of the item that stands for it, so that the view can bring it into sight.</summary>
    public event Action<Guid>? Added;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial string Input { get; set; } = "";

    private readonly IEntryService _entries;
    private readonly IEntrySuggestionService _suggestions;
    private readonly IShoppingListService _lists;
    private readonly IAmountService _amounts;
    private readonly IIconService _icons;
    private readonly IKeyboardService _keyboard;
    private readonly INotificationService _notifications;
    private readonly ImportViewModel _import;

    public EntryViewModel(
        IEntryService entries,
        IEntrySuggestionService suggestions,
        IShoppingListService lists,
        IVocabularyService vocabulary,
        IAmountService amounts,
        IIconService icons,
        IKeyboardService keyboard,
        INotificationService notifications,
        ImportViewModel import,
        AppTexts texts)
    {
        _entries = entries;
        _suggestions = suggestions;
        _lists = lists;
        _amounts = amounts;
        _icons = icons;
        _keyboard = keyboard;
        _notifications = notifications;
        _import = import;
        Texts = texts;

        _lists.Changed += Suggest;
        vocabulary.Changed += Suggest;
        Suggest();
    }

    private bool CanAdd => !string.IsNullOrWhiteSpace(Input);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add() => Add(Input);

    [RelayCommand]
    private void AddSuggestion(SuggestionViewModel suggestion) => Add(suggestion.Text);

    /// <summary>Takes over pasted text that is more than an entry: a link to a list, or several lines.</summary>
    [RelayCommand(CanExecute = nameof(CanImport))]
    private void Import(string? text) => _import.Open(text ?? "");

    private bool CanImport(string? text) => text is not null && _import.IsList(text);

    partial void OnInputChanged(string value) => Suggest();

    private void Add(string text)
    {
        var result = _entries.Add(text);
        _keyboard.FinishWord();
        Input = "";
        Report(result);
    }

    private void Report(EntryResult result)
    {
        var item = result.Added.Item;
        if (result.Typed is { } typed)
            _notifications.Show(AppTexts.Fill(Texts.Corrected, typed.Name, item.Name), Texts.Undo, () => Report(_entries.KeepSpelling(result)));
        else if (result.Added.Outcome == AddOutcome.AmountChanged && item.Amount is { } amount)
            _notifications.Show(AppTexts.Fill(Texts.AmountChanged, item.Name, _amounts.Format(amount)), Texts.Undo, () => _lists.Revert(result.Added));
        else if (result.Added.Outcome == AddOutcome.AlreadyListed)
            _notifications.Show(AppTexts.Fill(Texts.AlreadyListed, item.Name));

        Added?.Invoke(item.Id);
    }

    private void Suggest()
        => Suggestions.SyncWith([.. _suggestions.Suggest(Input).Select(entry => new SuggestionViewModel(entry.Name, entry.Text, _icons.GetImage(entry.Look.Icon), entry.IsListed))]);
}
