namespace Listomato.Service.SendServ;

/// <summary>For platforms without such a menu.</summary>
public sealed class NoSendService : ISendService
{
    public bool IsSupported => false;

    public Task SendAsync(string title, string link) => throw new PlatformNotSupportedException("This platform has no menu to send links.");
}
