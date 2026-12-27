using Avalonia;
using Avalonia.Headless;

using Listomato.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace Listomato.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
    {
        App.ConfigurePlatformServices = services => TestServices.UseIsolatedPlatform(services);

        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
