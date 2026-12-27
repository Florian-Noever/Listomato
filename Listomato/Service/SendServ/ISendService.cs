namespace Listomato.Service.SendServ;

/// <summary>Hands links to another app, such as a messenger, through the menu the system has for that.</summary>
public interface ISendService
{
    bool IsSupported { get; }

    Task SendAsync(string title, string link);
}
