using System.Runtime.InteropServices.JavaScript;

using Avalonia;
using Avalonia.Browser;
using Avalonia.Logging;

using Listomato;
using Listomato.Browser.Interop;
using Listomato.Browser.Service;
using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Service.LanguageServ;
using Listomato.Service.KeyboardServ;

using Microsoft.Extensions.DependencyInjection;

internal sealed partial class Program
{
    /// <param name="args">The preferred language of the browser, which main.js hands over.</param>
    private static async Task Main(string[] args)
    {
        await JSHost.ImportAsync(KeyboardInterop.ModuleName, KeyboardInterop.ModuleUrl);
        var language = new BrowserLanguageProvider(args.FirstOrDefault() ?? "");
        App.ConfigurePlatformServices = services =>
        {
            services.AddSingleton<IAppDataStore, BrowserAppDataStore>();
            services.AddSingleton<ISystemLanguageProvider>(language);
            services.AddSingleton<IKeyboardService, BrowserKeyboardService>();
        };

        await BuildAvaloniaApp()
            .WithInterFont()
#if DEBUG
            .WithDeveloperTools()
            .LogToTextWriter(Console.Out, LogEventLevel.Warning)
#endif
            .StartBrowserAppAsync("out");
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>();

    /// <summary>Called by the page when it is hidden, as a closed tab does not wait for saves that are still under way.</summary>
    [JSExport]
    internal static Task FlushStoredStateAsync() => App.FlushStoredStateAsync();

    /// <summary>Called by the page for typed text that Avalonia does not take over by itself.</summary>
    [JSExport]
    internal static void InsertText(string text) => BrowserKeyboardService.Insert(text);

    /// <summary>Called by the page when the keyboard corrects a word that is already in the text box.</summary>
    [JSExport]
    internal static void ReplaceText(string text, int start, int end) => BrowserKeyboardService.Replace(text, start, end);
}
