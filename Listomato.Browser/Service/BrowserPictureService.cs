using Listomato.Browser.Interop;
using Listomato.Service.PictureServ;

namespace Listomato.Browser.Service;

internal sealed class BrowserPictureService : IPictureService
{
    public bool CanSend { get; } = PlatformInterop.CanSendPictures();

    public Task DeliverAsync(string fileName, byte[] png) => PlatformInterop.DeliverPictureAsync(fileName, png);
}
