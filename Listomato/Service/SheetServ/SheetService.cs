using CommunityToolkit.Mvvm.ComponentModel;

using Listomato.ViewModels;

namespace Listomato.Service.SheetServ;

public sealed partial class SheetService : ObservableObject, ISheetService
{
    [ObservableProperty]
    public partial SheetViewModel? Content { get; private set; }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    public void Open(SheetViewModel content)
    {
        ArgumentNullException.ThrowIfNull(content);

        Content = content;
        IsOpen = true;
    }

    public void Close() => IsOpen = false;
}
