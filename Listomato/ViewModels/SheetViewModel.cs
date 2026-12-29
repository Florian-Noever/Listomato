using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Listomato.ViewModels;

/// <summary>The content of a sheet, which can lead to a second page and back.</summary>
public abstract partial class SheetViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    public partial bool IsOnSecondPage { get; protected set; }

    [RelayCommand(CanExecute = nameof(IsOnSecondPage))]
    protected virtual void GoBack() => IsOnSecondPage = false;
}
