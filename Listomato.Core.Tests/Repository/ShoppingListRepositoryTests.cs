using System.Text;

using Listomato.Core.Data.Lists;
using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Repository.ShoppingListRepo;

namespace Listomato.Core.Tests.Repository;

public sealed class ShoppingListRepositoryTests
{
    private static readonly DateTimeOffset _changedAt = new(2026, 12, 27, 18, 30, 0, TimeSpan.Zero);

    private readonly MemoryAppDataStore _store = new();
    private readonly ShoppingListRepository _repository;

    public ShoppingListRepositoryTests()
    {
        _repository = new ShoppingListRepository(_store);
    }

    [Fact]
    public async Task LoadAsync_NothingStored_ReturnsNoLists()
        => Assert.Empty(await _repository.LoadAsync(TestContext.Current.CancellationToken));

    [Fact]
    public async Task SaveAsync_ThenLoadAsync_RoundTripsLists()
    {
        var item = new ShoppingItem { Id = Guid.NewGuid(), Name = "Süßkartoffeln", IsChecked = true, ChangedAt = _changedAt };
        var list = new ShoppingList { Id = Guid.NewGuid(), Name = "Wochenende", Items = [item] };

        await _repository.SaveAsync([list], TestContext.Current.CancellationToken);
        var loaded = Assert.Single(await _repository.LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal((list.Id, list.Name), (loaded.Id, loaded.Name));
        Assert.Equal([item], loaded.Items);
    }

    [Theory]
    [InlineData("no json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{ "schemaVersion": 999, "lists": [] }""")]
    public async Task LoadAsync_ContentItCannotRead_Throws(string content)
    {
        _store.Documents[ShoppingListRepository.StorageKey] = Encoding.UTF8.GetBytes(content);

        var exception = await Assert.ThrowsAsync<UnreadableDataException>(() => _repository.LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal(ShoppingListRepository.StorageKey, exception.Key);
        Assert.Equal(content, Encoding.UTF8.GetString(exception.Content.Span));
    }
}
