using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace Listomato.Desktop.Service.LifetimeServ;

internal sealed class AppLifetimeService : IAppLifetimeService
{
    public void Shutdown() => (Application.Current?.ApplicationLifetime as IControlledApplicationLifetime)?.Shutdown();
}
