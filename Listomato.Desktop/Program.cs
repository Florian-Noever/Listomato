using Avalonia;

using Listomato.Data;
using Listomato.Desktop.Service.LifetimeServ;
using Listomato.Desktop.Service.UpdateServ;
using Listomato.Service.UpdateServ;
using Listomato.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Velopack;
using Velopack.Locators;

namespace Listomato.Desktop;

internal sealed class Program
{
    /// <summary>Stays the same when the services are built anew for another language, as it keeps an update that is ready to install.</summary>
    private static IAppInstallation? _installation;

    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build().Run();
        if (AppVersion.Current != AppVersion.Unreleased)
            App.ConfigurePlatformServices = AddUpdates;
        if (args is [var link])
            App.Receive(link);

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();

    private static void AddUpdates(IServiceCollection services)
    {
        services.AddSingleton<IUpdateService, GitHubUpdateService>();
        services.AddSingleton(provider => _installation ??= CreateInstallation(provider));
        services.AddSingleton<IAppUpdater, AppUpdater>();
        services.AddSingleton<IAppLifetimeService, AppLifetimeService>();
        services.AddSingleton<UpdateViewModel>();
    }

    private static IAppInstallation CreateInstallation(IServiceProvider services)
        => OperatingSystem.IsWindows() && VelopackLocator.IsCurrentSet && VelopackLocator.Current.CurrentlyInstalledVersion is not null
            ? new VelopackAppInstallation(VelopackLocator.Current, services.GetRequiredService<ILogger<VelopackAppInstallation>>())
            : new StandaloneAppInstallation();
}
