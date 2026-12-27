using Android.Views;

using Listomato.Service.ScreenServ;

namespace Listomato.Android.Service;

internal sealed class AndroidScreenService : IScreenService
{
    public bool IsSupported => true;

    public void KeepOn(bool isOn)
    {
        var window = MainActivity.Current?.Window;
        if (isOn)
            window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        else
            window?.ClearFlags(WindowManagerFlags.KeepScreenOn);
    }
}
