using System.Text;

using Listomato.Core.Repository.ShoppingListRepo;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.ShoppingListServ;

using Microsoft.Extensions.Logging.Abstractions;

namespace Listomato.Core.Tests.Service.ShoppingListServ;

public sealed class ShoppingListServiceTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 27, 18, 30, 0, TimeSpan.Zero);
    private static readonly ArticleMatcher _matcher = new(TestLanguage.CreateIndex(TestLanguage.German));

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

    [Fact]
    public async Task Changes_AreThereAfterARestart()
    {
        var service = await CreateLoadedAsync();
        service.Add("Milch");
        service.SetChecked(service.Add("Brot").Id, isChecked: true);
        await service.FlushAsync();

        var restarted = await CreateLoadedAsync();

        Assert.Equal([("Milch", false), ("Brot", true)], restarted.Current.Items.Select(item => (item.Name, item.IsChecked)));
        Assert.Equal(service.Current.Id, restarted.Current.Id);
    }

    [Fact]
    public async Task SetChecked_ChangesOnlyTheItemAndItsTime()
    {
        var service = await CreateLoadedAsync();
        var milk = service.Add("Milch");
        var bread = service.Add("Brot");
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

        var milk = service.Add("Milch");
        service.SetChecked(milk.Id, isChecked: true);
        service.SetChecked(milk.Id, isChecked: true);
        service.SetChecked(Guid.NewGuid(), isChecked: true);

        Assert.Equal(2, changes);
    }

    [Fact]
    public async Task LoadAsync_UnreadableList_KeepsACopyAndStartsEmpty()
    {
        _store.Documents[ShoppingListRepository.StorageKey] = Encoding.UTF8.GetBytes("no json");

        var service = await CreateLoadedAsync();
        service.Add("Milch");
        await service.FlushAsync();

        Assert.Single(service.Current.Items);
        Assert.Contains(_store.Documents, document => document.Key != ShoppingListRepository.StorageKey && Encoding.UTF8.GetString(document.Value) == "no json");
    }

    [Fact]
    public async Task LoadAsync_StorageNotAvailable_NeverOverwritesTheStoredList()
    {
        var stored = Encoding.UTF8.GetBytes("""{ "lists": [] }""");
        _store.Documents[ShoppingListRepository.StorageKey] = stored;
        _store.IsFailing = true;
        var service = await CreateLoadedAsync();
        _store.IsFailing = false;

        service.Add("Milch");
        await service.FlushAsync();

        Assert.Same(stored, _store.Documents[ShoppingListRepository.StorageKey]);
    }

    private async Task<ShoppingListService> CreateLoadedAsync()
    {
        var unreadable = new UnreadableDataService(_store, _clock, NullLogger<UnreadableDataService>.Instance);
        var service = new ShoppingListService(new ShoppingListRepository(_store), _matcher, unreadable, _clock, NullLogger<ShoppingListService>.Instance);
        await service.LoadAsync(TestContext.Current.CancellationToken);
        return service;
    }
}
