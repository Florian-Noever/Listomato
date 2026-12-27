namespace Listomato.Service.ScreenServ;

/// <summary>Keeps the screen from turning off.</summary>
public interface IScreenService
{
    bool IsSupported { get; }

    void KeepOn(bool isOn);
}
