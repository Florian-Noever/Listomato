using Listomato.Core.Extensions;
using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Core.Tests;

/// <summary>The services of the core with the storage in memory and a clock that stands still.</summary>
internal sealed class TestCore
{
    private static readonly DateTimeOffset _start = new(2026, 12, 27, 18, 30, 0, TimeSpan.Zero);

    public MemoryAppDataStore Store { get; }
    public FixedTimeProvider Clock { get; }

    private readonly string _language;
    private readonly ServiceProvider _services;

    private TestCore(string language, MemoryAppDataStore store, FixedTimeProvider clock)
    {
        _language = language;
        Store = store;
        Clock = clock;
        _services = CreateServices(language, store, clock);
    }

    /// <summary>Starts the core with everything loaded that the store holds, on a device with one or more languages.</summary>
    public static async Task<TestCore> StartAsync(string language = TestLanguage.German, MemoryAppDataStore? store = null, FixedTimeProvider? clock = null)
    {
        var core = new TestCore(language, store ?? new MemoryAppDataStore(), clock ?? new FixedTimeProvider(_start));
        await core.Get<ISettingsService>().LoadAsync(TestContext.Current.CancellationToken);
        await core.Get<IVocabularyService>().LoadAsync(TestContext.Current.CancellationToken);
        await core.Get<IShoppingListService>().LoadAsync(TestContext.Current.CancellationToken);
        await core.Get<IHistoryService>().LoadAsync(TestContext.Current.CancellationToken);
        return core;
    }

    public T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    /// <summary>Stores everything and starts again with it.</summary>
    public async Task<TestCore> RestartAsync()
    {
        await FlushAsync();
        return await StartAsync(_language, Store, Clock);
    }

    public Task FlushAsync() => Task.WhenAll(Get<IShoppingListService>().FlushAsync(), Get<IVocabularyService>().FlushAsync(), Get<IHistoryService>().FlushAsync(), Get<ISettingsService>().FlushAsync());

    private static ServiceProvider CreateServices(string language, MemoryAppDataStore store, FixedTimeProvider clock)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddListomatoCore();
        services.AddSingleton<IAppDataStore>(store);
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton<ISystemLanguageProvider>(new FixedLanguageProvider(language.Split(' ')));
        services.AddSingleton(provider => TestLanguage.Load(provider.GetRequiredService<ILanguageService>().Language.Code));
        return services.BuildServiceProvider();
    }

    private sealed record FixedLanguageProvider(IReadOnlyList<string> Tags) : ISystemLanguageProvider;
}
