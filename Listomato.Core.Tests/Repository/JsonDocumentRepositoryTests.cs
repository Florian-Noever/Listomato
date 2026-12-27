using System.Text;

using Listomato.Core.Data.Lists;
using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Repository.DocumentRepo;

namespace Listomato.Core.Tests.Repository;

public sealed class JsonDocumentRepositoryTests
{
    private static readonly DateTimeOffset _changedAt = new(2026, 12, 27, 18, 30, 0, TimeSpan.Zero);

    private readonly MemoryAppDataStore _store = new();
    private readonly JsonDocumentRepository<ShoppingListFile> _repository;

    public JsonDocumentRepositoryTests()
    {
        _repository = new JsonDocumentRepository<ShoppingListFile>(_store, DocumentFormats.ShoppingLists);
    }

    [Fact]
    public async Task LoadAsync_NothingStored_ReturnsNull()
        => Assert.Null(await _repository.LoadAsync(TestContext.Current.CancellationToken));

    [Fact]
    public async Task SaveAsync_ThenLoadAsync_RoundTripsTheDocument()
    {
        var item = new ShoppingItem { Id = Guid.NewGuid(), Name = "Süßkartoffeln", IsChecked = true, ChangedAt = _changedAt };
        var list = new ShoppingList { Id = Guid.NewGuid(), Name = "Wochenende", Items = [item] };

        await _repository.SaveAsync(new ShoppingListFile { Lists = [list] }, TestContext.Current.CancellationToken);
        var loaded = await _repository.LoadAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(loaded);
        var loadedList = Assert.Single(loaded.Lists);
        Assert.Equal((list.Id, list.Name), (loadedList.Id, loadedList.Name));
        Assert.Equal([item], loadedList.Items);
    }

    [Theory]
    [InlineData("no json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{ "lists": null }""")]
    [InlineData("""{ "schemaVersion": 999, "lists": [] }""")]
    public async Task LoadAsync_ContentItCannotRead_Throws(string content)
    {
        _store.Documents[DocumentFormats.ShoppingLists.Key] = Encoding.UTF8.GetBytes(content);

        var exception = await Assert.ThrowsAsync<UnreadableDataException>(() => _repository.LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal(DocumentFormats.ShoppingLists.Key, exception.Key);
        Assert.Equal(content, Encoding.UTF8.GetString(exception.Content.Span));
    }
}
