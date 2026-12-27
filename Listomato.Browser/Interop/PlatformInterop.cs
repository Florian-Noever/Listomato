using System.Runtime.InteropServices.JavaScript;

namespace Listomato.Browser.Interop;

internal static partial class PlatformInterop
{
    public const string ModuleName = "lm-platform";
    public const string ModuleUrl = "../lm-platform.js";

    [JSImport("canSend", ModuleName)]
    internal static partial bool CanSend();

    [JSImport("send", ModuleName)]
    internal static partial Task SendAsync(string title, string url);

    [JSImport("canKeepScreenOn", ModuleName)]
    internal static partial bool CanKeepScreenOn();

    [JSImport("keepScreenOn", ModuleName)]
    internal static partial void KeepScreenOn(bool isOn);
}
