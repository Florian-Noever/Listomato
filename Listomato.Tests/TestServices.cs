using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Service.LanguageServ;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests;

/// <summary>Builds the application's services with the storage in memory and the language of the device chosen by the test.</summary>
internal static class TestServices
{
    public const string German = "de";
    public const string English = "en";

    public static ServiceProvider Create(string language = German, IAppDataStore? store = null, TimeProvider? clock = null, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        App.ConfigureServices(services);
        UseIsolatedPlatform(services, language, store);
        if (clock is not null)
            services.AddSingleton(clock);
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    public static void UseIsolatedPlatform(IServiceCollection services, string language = German, IAppDataStore? store = null)
    {
        services.AddSingleton(store ?? new MemoryAppDataStore());
        services.AddSingleton<ISystemLanguageProvider>(new FixedLanguageProvider(language));
    }

    private sealed record FixedLanguageProvider(params IReadOnlyList<string> Tags) : ISystemLanguageProvider;
}
