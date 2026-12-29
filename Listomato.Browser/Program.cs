using System.Runtime.InteropServices.JavaScript;

using Avalonia;
using Avalonia.Browser;
using Avalonia.Logging;
using Avalonia.Media.Fonts;

using Listomato;
using Listomato.Browser.Interop;
using Listomato.Browser.Service;
using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.ShareServ;
using Listomato.Service.FontServ;
using Listomato.Service.KeyboardServ;
using Listomato.Service.PictureServ;
using Listomato.Service.ScreenServ;
using Listomato.Service.SendServ;

using Microsoft.Extensions.DependencyInjection;

internal sealed partial class Program
{
    /// <param name="args">The preferred languages of the user and the address of the page, which main.js hands over.</param>
    private static async Task Main(string[] args)
    {
        await Task.WhenAll(
            JSHost.ImportAsync(KeyboardInterop.ModuleName, KeyboardInterop.ModuleUrl),
            JSHost.ImportAsync(PlatformInterop.ModuleName, PlatformInterop.ModuleUrl));
        var language = new BrowserLanguageProvider(args[0]);
        var address = new ShareAddress(args[1]);
        var fonts = new Lazy<WebFontCollection>(static () => new WebFontCollection());
        App.ConfigurePlatformServices = services =>
        {
            services.AddSingleton<IAppDataStore, BrowserAppDataStore>();
            services.AddSingleton<ISystemLanguageProvider>(language);
            services.AddSingleton<IKeyboardService, BrowserKeyboardService>();
            services.AddSingleton<ISendService, BrowserSendService>();
            services.AddSingleton<IPictureService, BrowserPictureService>();
            services.AddSingleton<IScreenService, BrowserScreenService>();
            services.AddSingleton<IFontService, BrowserFontService>();
            services.AddSingleton(_ => fonts.Value);
            services.AddSingleton(address);
        };

        await BuildAvaloniaApp()
            .ConfigureFonts(manager =>
            {
                manager.AddFontCollection(fonts.Value);
                manager.AddFontCollection(new EmbeddedFontCollection(new Uri("fonts:LanguageNames"), new Uri("avares://Listomato.Browser/Assets/LanguageNames")));
            })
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

    /// <summary>Called by the page when it was opened with a link to a list or with text from another app.</summary>
    [JSExport]
    internal static void Receive(string text) => App.Receive(text);

    /// <summary>Called by the page for typed text that Avalonia does not take over by itself.</summary>
    [JSExport]
    internal static void InsertText(string text) => BrowserKeyboardService.Insert(text);

    /// <summary>Called by the page when the keyboard corrects a word that is already in the text box.</summary>
    [JSExport]
    internal static void ReplaceText(string text, int start, int end) => BrowserKeyboardService.Replace(text, start, end);
}
