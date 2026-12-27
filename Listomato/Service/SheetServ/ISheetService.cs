using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace Listomato.Service.SheetServ;

/// <summary>Shows one sheet at a time in front of the list.</summary>
public interface ISheetService : INotifyPropertyChanged
{
    /// <summary>The view model of the open sheet, or of the last one, which can still be seen while it closes.</summary>
    ObservableObject? Content { get; }

    bool IsOpen { get; set; }

    void Open(ObservableObject content);

    void Close();
}
