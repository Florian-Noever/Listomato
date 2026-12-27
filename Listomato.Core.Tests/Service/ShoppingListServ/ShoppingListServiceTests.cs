using System.Text;

using Listomato.Core.Data.Lists;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.TranslationServ;

using Microsoft.Extensions.Logging.Abstractions;

namespace Listomato.Core.Tests.Service.ShoppingListServ;

public sealed class ShoppingListServiceTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 27, 18, 30, 0, TimeSpan.Zero);
    private static readonly ArticleMatcher _matcher = new(TestLanguage.CreateIndex(TestLanguage.German));
    private static readonly AmountService _amounts = new(TestLanguage.Load(TestLanguage.German), _matcher);
    private static readonly TranslationService _translations = new(new EmbeddedCatalogRepository(), TestLanguage.Load(TestLanguage.German));
    private static readonly Amount _twoKilos = new(2, "kg");

    private readonly MemoryAppDataStore _store = new();
    private readonly FixedTimeProvider _clock = new(_start);

    [Fact]
    public async Task Add_KnownWord_IsSpelledAsInTheCatalogue()
    {
        var service = await CreateLoadedAsync();

        service.Add(" tomaten ");

        Assert.Equal("Tomaten", Assert.Single(service.Current.Items).Name);
    }

    [Theory]
    [InlineData("reife Tomaten")]
    [InlineData("Tomtaen")]
    [InlineData("Geschenk für Oma")]
    public async Task Add_AnyOtherText_IsKeptAsTyped(string text)
    {
        var service = await CreateLoadedAsync();

        service.Add(text);

        Assert.Equal(text, Assert.Single(service.Current.Items).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Add_NoText_Throws(string text)
    {
        var service = await CreateLoadedAsync();

        Assert.Throws<ArgumentException>(() => service.Add(text));
    }

    [Theory]
    [InlineData("Tomaten", "tomate")]
    [InlineData("Käse", "Kaese")]
    [InlineData("reife Tomaten", "Tomaten, reif")]
    [InlineData("Geschenk für Oma", "geschenk für oma")]
    [InlineData("🎁", " 🎁")]
    public async Task Add_WhatIsOpenAlready_LeavesTheListAsItIs(string listed, string text)
    {
        var service = await CreateLoadedAsync();
        var item = service.Add(listed).Item;

        var result = service.Add(text);

        Assert.Equal(new AddResult(item, AddOutcome.AlreadyListed, item), result);
        Assert.Equal([item], service.Current.Items);
    }

    [Theory]
    [InlineData("Tomaten", "Kirschtomaten")]
    [InlineData("Käse", "Gouda")]
    [InlineData("🎁", "🎂")]
    public async Task Add_SomethingSimilar_IsAnItemOfItsOwn(string listed, string text)
    {
        var service = await CreateLoadedAsync();
        service.Add(listed);

        Assert.Equal(AddOutcome.Added, service.Add(text).Outcome);
        Assert.Equal(2, service.Current.Items.Count);
    }

    [Fact]
    public async Task Add_WhatIsDone_IsToBeBoughtAgain()
    {
        var service = await CreateLoadedAsync();
        var milk = service.Add("Milch").Item;
        service.SetChecked(milk.Id, isChecked: true);

        var result = service.Add("milch");

        Assert.Equal((milk.Id, AddOutcome.Reopened), (result.Item.Id, result.Outcome));
        Assert.False(Assert.Single(service.Current.Items).IsChecked);
    }

    [Fact]
    public async Task IsOpen_TellsWhatIsStillToBeBought()
    {
        var service = await CreateLoadedAsync();
        service.Add("Tomaten");
        service.SetChecked(service.Add("Milch").Item.Id, isChecked: true);

        Assert.Equal((true, false, false), (service.IsOpen("Tomate"), service.IsOpen("Milch"), service.IsOpen("Brot")));
    }

    [Fact]
    public async Task Edit_IsSpelledAsInTheCatalogueAndKeepsTheRest()
    {
        var service = await CreateLoadedAsync();
        var item = service.Add("Brot").Item;
        service.SetChecked(item.Id, isChecked: true);

        service.Edit(item.Id, "milch", _twoKilos);

        Assert.Equal(item with { Name = "Milch", Amount = _twoKilos, IsChecked = true }, Assert.Single(service.Current.Items));
    }

    [Fact]
    public async Task Add_AmountOfWhatIsOpen_IsAddedToItsAmount()
    {
        var service = await CreateLoadedAsync("Kartoffeln");

        var first = service.Add("Kartoffeln", _twoKilos);
        var second = service.Add("Kartoffeln", new Amount(500, "g"));

        Assert.Equal((AddOutcome.AmountChanged, _twoKilos), (first.Outcome, first.Item.Amount));
        Assert.Equal((AddOutcome.AmountChanged, new Amount(2.5m, "kg")), (second.Outcome, second.Item.Amount));
        Assert.Equal([second.Item], service.Current.Items);
    }

    [Fact]
    public async Task Add_WhatIsDone_ForgetsTheAmountThatWasBought()
    {
        var service = await CreateLoadedAsync();
        service.SetChecked(service.Add("Kartoffeln", _twoKilos).Item.Id, isChecked: true);

        Assert.Null(service.Add("Kartoffeln").Item.Amount);
    }

    [Fact]
    public async Task Revert_EveryWayToAdd_LeavesTheListAsItWas()
    {
        var service = await CreateLoadedAsync("Kartoffeln", "Milch");
        service.SetChecked(service.Current.Items[1].Id, isChecked: true);
        var before = service.Current.Items;

        service.Revert(service.Add("Brot"));
        service.Revert(service.Add("Milch"));
        service.Revert(service.Add("Kartoffeln", _twoKilos));
        service.Revert(service.Add("Kartoffeln"));

        Assert.Equal(before, service.Current.Items);
    }

    [Fact]
    public async Task Remove_ThenRestore_PutsTheItemBackInItsPlace()
    {
        var service = await CreateLoadedAsync("Brot", "Milch", "Käse");
        var before = service.Current.Items;

        var removed = service.Remove(before[1].Id);
        var without = service.Current.Items;
        service.Restore(removed);

        Assert.Equal(["Brot", "Käse"], without.Select(item => item.Name));
        Assert.Equal(before, service.Current.Items);
    }

    [Fact]
    public async Task RemoveChecked_ThenRestore_PutsEverythingBackAndKeepsWhatIsNew()
    {
        var service = await CreateLoadedAsync("Brot", "Milch", "Käse", "Eier");
        service.SetChecked(service.Current.Items[0].Id, isChecked: true);
        service.SetChecked(service.Current.Items[2].Id, isChecked: true);

        var removed = service.RemoveChecked();
        var without = service.Current.Items.Select(item => item.Name).ToArray();
        service.Add("Tee");
        service.Restore(removed);

        Assert.Equal(["Milch", "Eier"], without);
        Assert.Equal(["Brot", "Milch", "Käse", "Eier", "Tee"], service.Current.Items.Select(item => item.Name));
    }

    [Fact]
    public async Task Lists_CreatedOpenedAndRenamed_AreThereAfterARestart()
    {
        var service = await CreateLoadedAsync("Brot");
        var first = service.Current.Id;
        service.CreateList(" Baumarkt ");
        service.Add("Schrauben");
        service.CreateList("Drogerie");
        service.RenameList(first, "Supermarkt");
        service.OpenList(service.Lists[1].Id);
        await service.FlushAsync();

        var restarted = await CreateLoadedAsync();

        Assert.Equal(["Supermarkt", "Baumarkt", "Drogerie"], restarted.Lists.Select(list => list.Name));
        Assert.Equal(("Baumarkt", "Schrauben"), (restarted.Current.Name, Assert.Single(restarted.Current.Items).Name));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public async Task RemoveList_TheOpenOne_OpensANeighbourUntilItIsRestored(int removedIndex, int neighbourIndex)
    {
        var service = await CreateLoadedAsync();
        service.CreateList("Baumarkt");
        service.CreateList("Drogerie");
        service.OpenList(service.Lists[removedIndex].Id);
        var before = service.Lists;

        var removed = service.RemoveList(service.Current.Id);
        var neighbour = service.Current;
        service.RestoreList(removed);

        Assert.Equal(before[neighbourIndex], neighbour);
        Assert.Equal(before, service.Lists);
        Assert.Equal(before[removedIndex], service.Current);
    }

    [Fact]
    public async Task RemoveList_TheOnlyOne_IsNotPossible()
    {
        var service = await CreateLoadedAsync("Brot");

        Assert.Throws<InvalidOperationException>(() => service.RemoveList(service.Current.Id));
    }

    [Fact]
    public async Task Undo_AfterAnotherListWasOpened_ChangesTheListOfTheItem()
    {
        var service = await CreateLoadedAsync("Brot", "Milch");
        var removed = service.Remove(service.Current.Items[0].Id);
        var added = service.Add("Eier");
        service.CreateList("Baumarkt");

        service.Restore(removed);
        service.Revert(added);

        Assert.Equal(["Brot", "Milch"], service.Lists[0].Items.Select(item => item.Name));
        Assert.Empty(service.Current.Items);
    }

    [Fact]
    public async Task AddAll_SeveralEntries_IsOneChange()
    {
        var service = await CreateLoadedAsync("Brot");
        var changes = 0;
        service.Changed += () => changes++;

        service.AddAll([new ParsedEntry("Milch", null), new ParsedEntry("brot", _twoKilos), new ParsedEntry("Eier", null)]);

        Assert.Equal(1, changes);
        Assert.Equal([("Brot", _twoKilos), ("Milch", null), ("Eier", null)], service.Current.Items.Select(item => (item.Name, item.Amount)));
    }

    [Fact]
    public async Task Remove_UnknownItem_ChangesNothing()
    {
        var service = await CreateLoadedAsync("Brot");
        service.Changed += () => Assert.Fail("Nothing was removed.");

        Assert.Empty(service.Remove(Guid.NewGuid()));
        Assert.Empty(service.RemoveChecked());
    }

    [Fact]
    public async Task Changes_AreThereAfterARestart()
    {
        var service = await CreateLoadedAsync();
        service.Add("Milch", new Amount(1.5m, "l"));
        service.SetChecked(service.Add("Brot").Item.Id, isChecked: true);
        await service.FlushAsync();

        var restarted = await CreateLoadedAsync();

        Assert.Equal(service.Current.Items, restarted.Current.Items);
        Assert.Equal(service.Current.Id, restarted.Current.Id);
    }

    [Fact]
    public async Task SetChecked_ChangesOnlyTheItemAndItsTime()
    {
        var service = await CreateLoadedAsync();
        var milk = service.Add("Milch").Item;
        var bread = service.Add("Brot").Item;
        _clock.Now += TimeSpan.FromHours(1);

        service.SetChecked(bread.Id, isChecked: true);

        Assert.Equal([milk, bread with { IsChecked = true, ChangedAt = _clock.Now }], service.Current.Items);
    }

    [Fact]
    public async Task Changed_IsRaisedOnlyWhenSomethingChanges()
    {
        var service = await CreateLoadedAsync();
        var changes = 0;
        service.Changed += () => changes++;

        var milk = service.Add("Milch").Item;
        service.SetChecked(milk.Id, isChecked: true);
        service.SetChecked(milk.Id, isChecked: true);
        service.SetChecked(Guid.NewGuid(), isChecked: true);

        Assert.Equal(2, changes);
    }

    [Fact]
    public async Task LoadAsync_UnreadableList_KeepsACopyAndStartsEmpty()
    {
        _store.Documents[DocumentFormats.ShoppingLists.Key] = Encoding.UTF8.GetBytes("no json");

        var service = await CreateLoadedAsync();
        service.Add("Milch");
        await service.FlushAsync();

        Assert.Single(service.Current.Items);
        Assert.Contains(_store.Documents, document => document.Key != DocumentFormats.ShoppingLists.Key && Encoding.UTF8.GetString(document.Value) == "no json");
    }

    [Fact]
    public async Task LoadAsync_StorageNotAvailable_NeverOverwritesTheStoredList()
    {
        var stored = Encoding.UTF8.GetBytes("""{ "lists": [] }""");
        _store.Documents[DocumentFormats.ShoppingLists.Key] = stored;
        _store.IsFailing = true;
        var service = await CreateLoadedAsync();
        _store.IsFailing = false;

        service.Add("Milch");
        await service.FlushAsync();

        Assert.Same(stored, _store.Documents[DocumentFormats.ShoppingLists.Key]);
    }

    private async Task<ShoppingListService> CreateLoadedAsync(params string[] items)
    {
        var unreadable = new UnreadableDataService(_store, _clock, NullLogger<UnreadableDataService>.Instance);
        var service = new ShoppingListService(new JsonDocumentRepository<ShoppingListFile>(_store, DocumentFormats.ShoppingLists), _matcher, _amounts, _translations, unreadable, _clock, NullLogger<ShoppingListService>.Instance);
        await service.LoadAsync(TestContext.Current.CancellationToken);
        foreach (var item in items)
            service.Add(item);
        return service;
    }
}
