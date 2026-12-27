using Listomato.Browser.Interop;
using Listomato.Service.SendServ;

namespace Listomato.Browser.Service;

internal sealed class BrowserSendService : ISendService
{
    public bool IsSupported { get; } = PlatformInterop.CanSend();

    public Task SendAsync(string title, string link) => PlatformInterop.SendAsync(title, link);
}
