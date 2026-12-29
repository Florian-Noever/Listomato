using Avalonia.Headless.XUnit;

using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.ViewModels;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.ViewModels;

public sealed class ItemEditorViewModelTests : IDisposable
{
    private const string NoUnit = "Ohne Einheit";

    private readonly ServiceProvider _services = TestServices.Create();
    private readonly ItemEditorViewModel _editor;

    public ItemEditorViewModelTests()
    {
        App.LoadStoredStateAsync(_services).GetAwaiter().GetResult();
        _editor = _services.GetRequiredService<ItemEditorViewModel>();
    }

    public void Dispose() => _services.Dispose();

    [AvaloniaTheory]
    [InlineData("Mais", "", NoUnit)]
    [InlineData("3 Mais", "3", NoUnit)]
    [InlineData("1 Dose Mais", "1", "Dose")]
    [InlineData("2 Dosen Mais", "2", "Dosen")]
    [InlineData("0,5 l Milch", "0,5", "l")]
    [InlineData("2 x 500 g Nudeln", "2 × 500", "g")]
    [InlineData("2-3 kg Kartoffeln", "2-3", "kg")]
    [InlineData("ein paar Äpfel", "ein paar", NoUnit)]
    public void Open_AnItem_ShowsItsAmountAndUnitApart(string entry, string amount, string unit)
    {
        Open(entry);

        Assert.Equal((amount, unit), (_editor.AmountText, _editor.Unit?.Name));
    }

    [AvaloniaTheory]
    [InlineData("Milch", "2", "Flaschen", "2 Flaschen")]
    [InlineData("Milch", "", "Flasche", "1 Flasche")]
    [InlineData("Milch", "ein paar", "Flaschen", "ein paar Flaschen")]
    [InlineData("2 Flaschen Milch", "3", null, "3 Flaschen")]
    [InlineData("2 Flaschen Milch", "3x", null, "3 Flaschen")]
    [InlineData("2 Flaschen Milch", "2", NoUnit, "2×")]
    [InlineData("2 Flaschen Milch", "", null, null)]
    [InlineData("2 Flaschen Milch", "", "Packung", "1 Packung")]
    [InlineData("2 Flaschen Milch", "ein paar", null, "ein paar")]
    [InlineData("2 Flaschen Milch", "2 l", null, "2 l")]
    [InlineData("2 x 500 g Nudeln", "3 x 250", null, "3 × 250 g")]
    public void Save_AmountAndUnit_PutsThemTogether(string entry, string amount, string? unit, string? expected)
    {
        Open(entry);

        _editor.AmountText = amount;
        if (unit is not null)
            Choose(unit);
        _editor.SaveCommand.Execute(null);

        Assert.Equal(expected, Item.AmountText);
    }

    [AvaloniaFact]
    public void Save_AmountInFrontOfTheName_GetsTheChosenUnit()
    {
        Open("Mais");

        _editor.Name = "2 Mais";
        Choose("Dose");
        _editor.SaveCommand.Execute(null);

        Assert.Equal(("Mais", "2 Dosen"), (Item.Name, Item.AmountText));
    }

    [AvaloniaFact]
    public void AmountText_WithAUnit_ChoosesItUntilItIsDeleted()
    {
        Open("Mehl");

        _editor.AmountText = "500 g";
        var typed = _editor.Unit?.Name;
        _editor.AmountText = "500";

        Assert.Equal(("g", NoUnit), (typed, _editor.Unit?.Name));
    }

    [AvaloniaFact]
    public void Unit_ChosenInPlaceOfATypedOne_TakesThatOffTheText()
    {
        Open("Mehl");
        _editor.AmountText = "500 g";

        Choose("Packungen");

        Assert.Equal(("500", "Packungen"), (_editor.AmountText, _editor.Unit?.Name));
    }

    [AvaloniaFact]
    public void Units_AreCalledAsBehindTheNumber()
    {
        Open("Mais");
        var can = _editor.Units.Single(unit => unit.Id == "can");
        var names = new List<string> { can.Name };

        foreach (var amount in (string[])["2", "1", "1 kg"])
        {
            _editor.AmountText = amount;
            names.Add(can.Name);
        }

        Assert.Equal(["Dose", "Dosen", "Dose", "Dose"], names);
    }

    [AvaloniaFact]
    public void Units_ShowAForeignOneOnlyForTheItemThatHasIt()
    {
        Open("2 oz Safran");
        var foreign = (_editor.Unit?.Name, _editor.Units.Count(unit => unit.Id == "oz"));

        Open("Milch");

        Assert.Equal(("oz", 1), foreign);
        Assert.DoesNotContain(_editor.Units, unit => unit.Id == "oz");
    }

    /// <summary>The item that was added last.</summary>
    private ItemViewModel Item
    {
        get
        {
            var id = _services.GetRequiredService<IShoppingListService>().Current.Items[^1].Id;
            return _services.GetRequiredService<ItemListViewModel>().Sections.SelectMany(section => section.Items).Single(item => item.Item.Id == id);
        }
    }

    private void Open(string entry)
    {
        _services.GetRequiredService<IEntryService>().Add(entry);
        _editor.Open(Item);
    }

    private void Choose(string unit) => _editor.Unit = _editor.Units.Single(choice => choice.Name == unit);
}
