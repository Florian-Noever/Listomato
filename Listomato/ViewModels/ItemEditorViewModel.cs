using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;
using Listomato.Data;
using Listomato.Service.IconServ;
using Listomato.Service.ItemRemovalServ;
using Listomato.Service.SheetServ;

namespace Listomato.ViewModels;

/// <summary>Changes or deletes one item of the list. The chosen symbol and department are remembered for the same entry on every list.</summary>
public sealed partial class ItemEditorViewModel : ObservableObject
{
    public AppTexts Texts { get; }
    public IconPickerViewModel Picker { get; }
    public IReadOnlyList<DepartmentChoice> Departments { get; }

    /// <summary>Whether the symbols to choose from are shown instead of the item.</summary>
    [ObservableProperty]
    public partial bool IsPicking { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial string AmountText { get; set; } = "";

    /// <summary>The symbol the item will have; null when there is none.</summary>
    [ObservableProperty]
    public partial IImage? Icon { get; private set; }

    [ObservableProperty]
    public partial DepartmentChoice? Department { get; set; }

    private readonly IShoppingListService _lists;
    private readonly IAmountService _amounts;
    private readonly ILookService _looks;
    private readonly IVocabularyService _vocabulary;
    private readonly IIconService _icons;
    private readonly IItemRemovalService _removal;
    private readonly ISheetService _sheets;
    private Guid _itemId;
    private ItemLook _look = new(null, Core.Data.Catalog.Department.Other);
    private bool _hasOwnLook;

    public ItemEditorViewModel(
        IShoppingListService lists,
        IAmountService amounts,
        ILookService looks,
        IVocabularyService vocabulary,
        IIconService icons,
        IItemRemovalService removal,
        ISheetService sheets,
        IconPickerViewModel picker,
        AppTexts texts)
    {
        _lists = lists;
        _amounts = amounts;
        _looks = looks;
        _vocabulary = vocabulary;
        _icons = icons;
        _removal = removal;
        _sheets = sheets;
        Picker = picker;
        Texts = texts;
        Departments = [.. texts.Departments.OrderBy(department => department.Key).Select(department => new DepartmentChoice(department.Key, department.Value))];

        Picker.Picked += OnIconPicked;
    }

    private bool CanSave => !string.IsNullOrWhiteSpace(Name);

    public void Open(ItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);

        _itemId = item.Item.Id;
        _hasOwnLook = false;
        IsPicking = false;
        Name = item.Name;
        AmountText = item.AmountText ?? "";
        ShowLook(_looks.GetLook(Name));
        _sheets.Open(this);
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        var (name, amount) = Read();
        _lists.Edit(_itemId, name, amount);
        if (_hasOwnLook)
            RememberLook(name);
        _sheets.Close();
    }

    [RelayCommand]
    private void Delete()
    {
        _sheets.Close();
        _removal.Remove(_itemId);
    }

    [RelayCommand]
    private void ChooseIcon()
    {
        Picker.Start();
        IsPicking = true;
    }

    [RelayCommand]
    private void StopChoosing() => IsPicking = false;

    partial void OnNameChanged(string value)
    {
        if (!_hasOwnLook)
            ShowLook(_looks.GetLook(value));
    }

    partial void OnDepartmentChanged(DepartmentChoice? value)
    {
        if (value is null || value.Value == _look.Department)
            return;

        _look = _look with { Department = value.Value };
        _hasOwnLook = true;
    }

    private void OnIconPicked(string? name)
    {
        ShowLook(_look with { Icon = name ?? _looks.GetRecognizedLook(Name).Icon });
        _hasOwnLook = true;
        IsPicking = false;
    }

    private void ShowLook(ItemLook look)
    {
        _look = look;
        Icon = _icons.GetImage(look.Icon);
        Department = Departments.First(department => department.Value == look.Department);
    }

    /// <summary>An amount in front of the name counts as well, as long as the field for it is empty.</summary>
    private ParsedEntry Read() => _amounts.Parse(AmountText) is { } amount ? new ParsedEntry(Name, amount) : _amounts.Split(Name);

    private void RememberLook(string name)
    {
        var recognized = _looks.GetRecognizedLook(name);
        _vocabulary.SetLook(name, _look.Icon == recognized.Icon ? null : _look.Icon, _look.Department == recognized.Department ? null : _look.Department);
    }
}
