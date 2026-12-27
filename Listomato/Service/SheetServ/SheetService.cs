using CommunityToolkit.Mvvm.ComponentModel;

namespace Listomato.Service.SheetServ;

public sealed partial class SheetService : ObservableObject, ISheetService
{
    [ObservableProperty]
    public partial ObservableObject? Content { get; private set; }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    public void Open(ObservableObject content)
    {
        ArgumentNullException.ThrowIfNull(content);

        Content = content;
        IsOpen = true;
    }

    public void Close() => IsOpen = false;
}
