namespace Listomato.Service.PictureServ;

/// <summary>Hands pictures to another app through the menu the system has for that, or saves them where there is none.</summary>
public interface IPictureService
{
    /// <summary>Whether the system has such a menu.</summary>
    bool CanSend { get; }

    Task DeliverAsync(string fileName, byte[] png);
}
