namespace Listomato.Desktop.Service.LifetimeServ;

internal interface IAppLifetimeService
{
    /// <summary>Closes the app the way its window does, so that it stores what it has to on the way out.</summary>
    void Shutdown();
}
