using System.Text;

using Listomato.Core.Data.Settings;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.SettingsServ;

using Microsoft.Extensions.Logging.Abstractions;

namespace Listomato.Core.Tests.Service.SettingsServ;

public sealed class SettingsServiceTests
{
    private readonly MemoryAppDataStore _store = new();

    [Fact]
    public async Task Update_IsThereAfterARestart()
    {
        var settings = await CreateLoadedAsync();
        settings.Update(current => current with { KnowsItemActions = true });
        await settings.FlushAsync();

        var restarted = await CreateLoadedAsync();

        Assert.True(restarted.Current.KnowsItemActions);
    }

    [Fact]
    public async Task Changed_IsRaisedOnlyWhenSomethingChanges()
    {
        var settings = await CreateLoadedAsync();
        var changes = 0;
        settings.Changed += () => changes++;

        settings.Update(current => current with { KnowsItemActions = true });
        settings.Update(current => current with { KnowsItemActions = true });

        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task LoadAsync_SettingsOfAnOlderVersion_HaveTheDefaultsOfWhatIsNew()
    {
        _store.Documents[DocumentFormats.Settings.Key] = """{ "knowsItemActions": true }"""u8.ToArray();

        Assert.Equal(new AppSettings { KnowsItemActions = true }, (await CreateLoadedAsync()).Current);
    }

    [Fact]
    public async Task LoadAsync_UnreadableSettings_StartsWithTheDefaults()
    {
        _store.Documents[DocumentFormats.Settings.Key] = Encoding.UTF8.GetBytes("no json");

        Assert.Equal(new AppSettings(), (await CreateLoadedAsync()).Current);
    }

    private async Task<SettingsService> CreateLoadedAsync()
    {
        var unreadable = new UnreadableDataService(_store, TimeProvider.System, NullLogger<UnreadableDataService>.Instance);
        var settings = new SettingsService(new JsonDocumentRepository<AppSettings>(_store, DocumentFormats.Settings), unreadable, NullLogger<SettingsService>.Instance);
        await settings.LoadAsync(TestContext.Current.CancellationToken);
        return settings;
    }
}
