using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Listomato.Core.Extensions;
using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;
using Listomato.Repository.IconRepo;
using Listomato.Repository.TextRepo;
using Listomato.Service.IconServ;
using Listomato.Service.ItemRemovalServ;
using Listomato.Service.KeyboardServ;
using Listomato.Service.NotificationServ;
using Listomato.ViewModels;
using Listomato.Views;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Listomato;

public sealed partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    /// <summary>
    /// Set by a platform head before the application starts to replace or add platform-specific services.
    /// </summary>
    public static Action<IServiceCollection>? ConfigurePlatformServices { get; set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = Services.GetRequiredService<MainWindow>();
            desktop.Exit += (_, _) => FlushStoredStateAsync().GetAwaiter().GetResult();
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
        {
            activity.MainViewFactory = () => Services.GetRequiredService<MainView>();
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = Services.GetRequiredService<MainView>();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Waits until every change is stored, as the app can end at any time once it is closed or hidden.</summary>
    public static Task FlushStoredStateAsync()
        => Services is null
            ? Task.CompletedTask
            : Task.WhenAll(
                Services.GetRequiredService<IShoppingListService>().FlushAsync(),
                Services.GetRequiredService<IVocabularyService>().FlushAsync(),
                Services.GetRequiredService<ISettingsService>().FlushAsync());

    internal static void ConfigureServices(IServiceCollection services)
    {
#if DEBUG
        var minLevel = LogLevel.Debug;
#else
        var minLevel = LogLevel.Warning;
#endif
        services.AddLogging(builder =>
        {
            // The queue of AddConsole() needs a second thread, which the browser does not have.
            if (OperatingSystem.IsBrowser())
                builder.AddProvider(new SyncConsoleLoggerProvider());
            else
                builder.AddConsole();

            builder.SetMinimumLevel(minLevel);
        });

        services.AddListomatoCore();

        // repositories
        services.AddSingleton<ITextRepository, EmbeddedTextRepository>();
        services.AddSingleton<IIconRepository, AssetIconRepository>();
        services.AddSingleton(provider => provider.GetRequiredService<ITextRepository>().Load(provider.GetRequiredService<ILanguageService>().Code));

        // services
        services.AddSingleton<IIconService, IconService>();
        services.AddSingleton<IKeyboardService, PlatformKeyboardService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<IItemRemovalService, ItemRemovalService>();

        // views
        services.AddTransient<MainWindow>();
        services.AddTransient<MainView>();

        // view models
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<ItemEditorViewModel>();
        services.AddSingleton<IconPickerViewModel>();

        ConfigurePlatformServices?.Invoke(services);
    }

    private sealed class SyncConsoleLoggerProvider : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new SyncConsoleLogger(categoryName);
        public void Dispose() { }
    }

    private sealed class SyncConsoleLogger(string categoryName) : ILogger
    {
        public bool IsEnabled(LogLevel logLevel) => true;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Console.WriteLine($"[{logLevel}] {categoryName}: {formatter(state, exception)}");
            if (exception is not null)
                Console.WriteLine(exception.ToString());
        }
    }
}
