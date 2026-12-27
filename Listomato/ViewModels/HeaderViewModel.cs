using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Service.ShoppingListServ;
using Listomato.Data;

namespace Listomato.ViewModels;

/// <summary>Names the open list and leads to the other lists, to sharing and to the settings.</summary>
public sealed partial class HeaderViewModel : ObservableObject
{
    public AppTexts Texts { get; }
    public string Title => Texts.GetName(_lists.Current);
    public string CountText => Texts.DescribeCounts(_lists.Current);

    private readonly IShoppingListService _lists;
    private readonly ListPickerViewModel _picker;
    private readonly SharingViewModel _sharing;
    private readonly SettingsViewModel _settings;

    public HeaderViewModel(IShoppingListService lists, ListPickerViewModel picker, SharingViewModel sharing, SettingsViewModel settings, AppTexts texts)
    {
        _lists = lists;
        _picker = picker;
        _sharing = sharing;
        _settings = settings;
        Texts = texts;

        _lists.Changed += OnListsChanged;
    }

    private bool CanShare => _lists.Current.Items.Any(item => !item.IsChecked);

    [RelayCommand]
    private void ChooseList() => _picker.Open();

    [RelayCommand(CanExecute = nameof(CanShare))]
    private void Share() => _sharing.Open();

    [RelayCommand]
    private void OpenSettings() => _settings.Open();

    private void OnListsChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(CountText));
        ShareCommand.NotifyCanExecuteChanged();
    }
}
