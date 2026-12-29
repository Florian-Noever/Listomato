using System.Collections.ObjectModel;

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

/// <summary>Changes or deletes one item of the list, with the symbols to choose from on the second page. The chosen symbol and department are remembered for the same entry on every list.</summary>
public sealed partial class ItemEditorViewModel : SheetViewModel
{
    public AppTexts Texts { get; }
    public IconPickerViewModel Picker { get; }
    public IReadOnlyList<DepartmentChoice> Departments { get; }

    /// <summary>None, the units people use, and behind them those that only this item has.</summary>
    public ObservableCollection<UnitChoice> Units { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial string AmountText { get; set; } = "";

    /// <summary>The unit of the amount. It follows one that is typed, and choosing another one takes its place.</summary>
    [ObservableProperty]
    public partial UnitChoice? Unit { get; set; }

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
    private readonly UnitChoice _noUnit;
    private Guid _itemId;
    private string? _formerUnit;
    private string? _typedUnit;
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
        _noUnit = new UnitChoice(null, texts.NoUnit);
        Units = [_noUnit, .. amounts.Units.Select(unit => new UnitChoice(unit, amounts.GetUnitName(unit, "")))];
        Departments = [.. texts.Departments.OrderBy(department => department.Key).Select(department => new DepartmentChoice(department.Key, department.Value))];

        Picker.Picked += OnIconPicked;
    }

    private bool CanSave => !string.IsNullOrWhiteSpace(Name);

    /// <summary>What is typed for the amount, with the unit that is typed behind it.</summary>
    private AmountParts Typed => Separate(_amounts.Parse(AmountText));

    public void Open(ItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);

        _itemId = item.Item.Id;
        _hasOwnLook = false;
        IsOnSecondPage = false;
        Name = item.Name;
        ShowAmount(item.Item.Amount);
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
        IsOnSecondPage = true;
    }

    partial void OnAmountTextChanged(string value)
    {
        var (text, unit) = Typed;
        foreach (var choice in Units)
            if (choice.Id is { } id)
                choice.Name = _amounts.GetUnitName(id, text);

        if (unit == _typedUnit)
            return;

        _typedUnit = unit;
        Unit = GetChoice(unit);
    }

    partial void OnUnitChanged(UnitChoice? value)
    {
        if (_typedUnit is null || value is null || value == GetChoice(_typedUnit))
            return;

        _typedUnit = null;
        AmountText = Typed.Text;
    }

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
        IsOnSecondPage = false;
    }

    private void ShowLook(ItemLook look)
    {
        _look = look;
        Icon = _icons.GetImage(look.Icon);
        Department = Departments.First(department => department.Value == look.Department);
    }

    private void ShowAmount(Amount? amount)
    {
        while (Units.Count > _amounts.Units.Count + 1)
            Units.RemoveAt(Units.Count - 1);

        (var text, _formerUnit) = Separate(amount);
        _typedUnit = null;
        AmountText = text;
        Unit = GetChoice(_formerUnit);
    }

    /// <summary>Finds the choice for a unit, or adds one. Two units that are called the same share one.</summary>
    private UnitChoice GetChoice(string? unit)
    {
        if (unit is null)
            return _noUnit;

        var name = _amounts.GetUnitName(unit, Typed.Text);
        var choice = Units.FirstOrDefault(choice => choice.Id == unit) ?? Units.FirstOrDefault(choice => choice.Name == name);
        if (choice is null)
            Units.Add(choice = new UnitChoice(unit, name));
        return choice;
    }

    private AmountParts Separate(Amount? amount) => amount is null ? new AmountParts("", null) : _amounts.Separate(amount);

    /// <summary>An amount in front of the name counts as well, as long as the field for it is empty.</summary>
    private ParsedEntry Read()
    {
        var entry = _amounts.Parse(AmountText) is { } amount ? new ParsedEntry(Name, amount) : _amounts.Split(Name);
        return GetWantedUnit() is { } unit ? entry with { Amount = _amounts.Combine(new AmountParts(Separate(entry.Amount).Text, unit)) } : entry;
    }

    /// <summary>The unit an item had goes with another number, but not with a description such as "a few", and not when the number was deleted.</summary>
    private string? GetWantedUnit() => Unit?.Id is { } unit && (unit != _formerUnit || _amounts.EndsWithNumber(Typed.Text)) ? unit : null;

    private void RememberLook(string name)
    {
        var recognized = _looks.GetRecognizedLook(name);
        _vocabulary.SetLook(name, _look.Icon == recognized.Icon ? null : _look.Icon, _look.Department == recognized.Department ? null : _look.Department);
    }
}
