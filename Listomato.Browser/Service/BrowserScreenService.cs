using Listomato.Browser.Interop;
using Listomato.Service.ScreenServ;

namespace Listomato.Browser.Service;

internal sealed class BrowserScreenService : IScreenService
{
    public bool IsSupported { get; } = PlatformInterop.CanKeepScreenOn();

    public void KeepOn(bool isOn) => PlatformInterop.KeepScreenOn(isOn);
}
