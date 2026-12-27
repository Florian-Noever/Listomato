namespace Listomato.Service.ScreenServ;

/// <summary>For platforms where the app leaves the screen to the system.</summary>
public sealed class NoScreenService : IScreenService
{
    public bool IsSupported => false;

    public void KeepOn(bool isOn)
    {
    }
}
