using System.ComponentModel;

using Listomato.ViewModels;

namespace Listomato.Service.SheetServ;

/// <summary>Shows one sheet at a time in front of the list.</summary>
public interface ISheetService : INotifyPropertyChanged
{
    /// <summary>The view model of the open sheet, or of the last one, which can still be seen while it closes.</summary>
    SheetViewModel? Content { get; }

    bool IsOpen { get; set; }

    void Open(SheetViewModel content);

    void Close();
}
