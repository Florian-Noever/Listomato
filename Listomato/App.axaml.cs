using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

using Listomato.Core.Extensions;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;
using Listomato.Data;
using Listomato.Repository.IconRepo;
using Listomato.Repository.NoticeRepo;
using Listomato.Repository.TextRepo;
using Listomato.Service.BrowserServ;
using Listomato.Service.ClipboardServ;
using Listomato.Service.DensityServ;
using Listomato.Service.FeedbackServ;
using Listomato.Service.FontServ;
using Listomato.Service.IconServ;
using Listomato.Service.ItemRemovalServ;
using Listomato.Service.KeyboardServ;
using Listomato.Service.NotificationServ;
using Listomato.Service.PictureServ;
using Listomato.Service.QrCodeServ;
using Listomato.Service.ScreenServ;
using Listomato.Service.SendServ;
using Listomato.Service.SheetServ;
using Listomato.Service.ThemeServ;
using Listomato.Service.TopLevelServ;
using Listomato.Service.UpdateServ;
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

    /// <summary>Raised after all services were built anew.</summary>
    internal static event Action? Restarted;

    /// <summary>Raised when there is a text for <see cref="TakeReceivedText"/>.</summary>
    internal static event Action? TextReceived;

    private static string? _receivedText;
    private static Task? _loading;

    public override void OnFrameworkInitializationCompleted()
    {
        Services = CreateServices();
        SetupSafetyNets();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { Content = new AppView() };
            desktop.Exit += (_, _) =>
            {
                FlushStoredStateAsync().GetAwaiter().GetResult();
                Services.GetService<IAppUpdater>()?.InstallIfReady();
            };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
        {
            activity.MainViewFactory = () => new AppView();
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = new AppView();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Called by a platform head with text that was opened with the app or sent to it, such as a link to a list.</summary>
    public static void Receive(string text)
    {
        _receivedText = text;
        TextReceived?.Invoke();
    }

    /// <summary>Waits until every change is stored, as the app can end at any time once it is closed or hidden.</summary>
    public static Task FlushStoredStateAsync()
        => _loading is not { IsCompletedSuccessfully: true }
            ? Task.CompletedTask
            : Task.WhenAll(
                Services.GetRequiredService<IShoppingListService>().FlushAsync(),
                Services.GetRequiredService<IVocabularyService>().FlushAsync(),
                Services.GetRequiredService<IHistoryService>().FlushAsync(),
                Services.GetRequiredService<ISettingsService>().FlushAsync());

    /// <summary>Loads what the app has stored, once for the services in use.</summary>
    internal static Task LoadStoredStateAsync() => _loading ??= LoadStoredStateAsync(Services);

    /// <summary>The settings come first: the language in them decides how the other services are built.</summary>
    internal static async Task LoadStoredStateAsync(IServiceProvider services)
    {
        await services.GetRequiredService<ISettingsService>().LoadAsync();
        await services.GetRequiredService<IVocabularyService>().LoadAsync();
        await services.GetRequiredService<IShoppingListService>().LoadAsync();
        await services.GetRequiredService<IHistoryService>().LoadAsync();
    }

    /// <summary>Builds all services anew, as most of them depend on the language.</summary>
    internal static async Task RestartAsync()
    {
        await FlushStoredStateAsync();
        Services = CreateServices();
        _loading = null;
        Restarted?.Invoke();
    }

    internal static string? TakeReceivedText()
    {
        var text = _receivedText;
        _receivedText = null;
        return text;
    }

    /// <summary>Logs errors that nothing else has handled, and keeps the app running.</summary>
    private static void SetupSafetyNets()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            Report(e.Exception);
            e.Handled = true;
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Report(e.Exception);
            e.SetObserved();
        };
    }

    private static void Report(Exception exception)
    {
        Services.GetRequiredService<ILogger<App>>().LogError(exception, "Unhandled exception");
        if (_loading is { IsCompletedSuccessfully: true })
            Dispatcher.UIThread.Post(() => Services.GetRequiredService<INotificationService>().Show(Services.GetRequiredService<AppTexts>().UnexpectedError));
    }

    private static ServiceProvider CreateServices()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        return services.BuildServiceProvider();
    }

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
        services.AddSingleton<INoticeRepository, EmbeddedNoticeRepository>();
        services.AddSingleton<IIconRepository, AssetIconRepository>();
        services.AddSingleton(provider => provider.GetRequiredService<ITextRepository>().Load(provider.GetRequiredService<ILanguageService>().Language.Code));

        // services
        services.AddSingleton<IIconService, IconService>();
        services.AddSingleton<ITopLevelProvider, TopLevelProvider>();
        services.AddSingleton<IClipboardService, ClipboardService>();
        services.AddSingleton<IBrowserService, BrowserService>();
        services.AddSingleton<IFeedbackService, GitHubFeedbackService>();
        services.AddSingleton<IKeyboardService, PlatformKeyboardService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<ISheetService, SheetService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IDensityService, DensityService>();
        services.AddSingleton<IScreenService, NoScreenService>();
        services.AddSingleton<IFontService, SystemFontService>();
        services.AddSingleton<ISendService, NoSendService>();
        services.AddSingleton<IPictureService, SavingPictureService>();
        services.AddSingleton<IQrCodeService, QrCodeService>();
        services.AddSingleton<IItemRemovalService, ItemRemovalService>();

        // views
        services.AddTransient<MainView>();

        // view models
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<HeaderViewModel>();
        services.AddSingleton<ItemListViewModel>();
        services.AddSingleton<EntryViewModel>();
        services.AddSingleton<ItemEditorViewModel>();
        services.AddSingleton<IconPickerViewModel>();
        services.AddSingleton<ListPickerViewModel>();
        services.AddSingleton<SharingViewModel>();
        services.AddSingleton<ImportViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<ShoppingYearViewModel>();
        services.AddSingleton<StoryViewModel>();
        services.AddSingleton<YearPresenter>();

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
