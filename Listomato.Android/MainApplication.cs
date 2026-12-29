using Android.App;
using Android.Runtime;

using Avalonia;
using Avalonia.Android;

using Listomato.Android.Service;
using Listomato.Service.PictureServ;
using Listomato.Service.ScreenServ;
using Listomato.Service.SendServ;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Android;

[Application]
public sealed class MainApplication(nint javaReference, JniHandleOwnership transfer) : AvaloniaAndroidApplication<App>(javaReference, transfer)
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        App.ConfigurePlatformServices = services =>
        {
            services.AddSingleton<ISendService, AndroidSendService>();
            services.AddSingleton<IPictureService, AndroidPictureService>();
            services.AddSingleton<IScreenService, AndroidScreenService>();
        };

        return base.CustomizeAppBuilder(builder)
            .WithInterFont();
    }
}
