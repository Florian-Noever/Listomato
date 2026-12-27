using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;
using Listomato.Service.NotificationServ;
using Listomato.Service.SheetServ;

namespace Listomato.ViewModels;

/// <summary>Opens, creates, renames and deletes lists.</summary>
public sealed partial class ListPickerViewModel : ObservableObject
{
    public AppTexts Texts { get; }

    [ObservableProperty]
    public partial IReadOnlyList<ListChoice> Lists { get; private set; } = [];

    /// <summary>Whether a list is being named instead of chosen.</summary>
    [ObservableProperty]
    public partial bool IsEditing { get; private set; }

    [ObservableProperty]
    public partial string EditorTitle { get; private set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial ListChoice? EditedList { get; private set; }

    private readonly IShoppingListService _lists;
    private readonly INotificationService _notifications;
    private readonly ISheetService _sheets;

    public ListPickerViewModel(IShoppingListService lists, INotificationService notifications, ISheetService sheets, AppTexts texts)
    {
        _lists = lists;
        _notifications = notifications;
        _sheets = sheets;
        Texts = texts;
    }

    private bool CanSave => !string.IsNullOrWhiteSpace(Name);

    private bool CanDelete => EditedList is not null && _lists.Lists.Count > 1;

    public void Open()
    {
        ShowLists();
        _sheets.Open(this);
    }

    [RelayCommand]
    private void Choose(ListChoice list)
    {
        _lists.OpenList(list.Id);
        _sheets.Close();
    }

    [RelayCommand]
    private void Create() => Edit(null);

    [RelayCommand]
    private void Edit(ListChoice? list)
    {
        EditedList = list;
        EditorTitle = list is null ? Texts.NewList : Texts.EditList;
        Name = list?.Name ?? "";
        IsEditing = true;
    }

    [RelayCommand]
    private void StopEditing() => ShowLists();

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        if (EditedList is { } list)
        {
            _lists.RenameList(list.Id, Name);
            ShowLists();
            return;
        }

        _lists.CreateList(Name);
        _sheets.Close();
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete()
    {
        if (EditedList is not { } list)
            return;

        var removed = _lists.RemoveList(list.Id);
        _sheets.Close();
        _notifications.Show(AppTexts.Fill(Texts.ListRemoved, list.Name), Texts.Undo, () => _lists.RestoreList(removed));
    }

    private void ShowLists()
    {
        IsEditing = false;
        Lists = [.. _lists.Lists.Select(list => new ListChoice(list.Id, Texts.GetName(list), Texts.DescribeCounts(list), list == _lists.Current))];
    }
}
