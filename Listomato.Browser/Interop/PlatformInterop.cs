using System.Runtime.InteropServices.JavaScript;

namespace Listomato.Browser.Interop;

internal static partial class PlatformInterop
{
    public const string ModuleName = "lm-platform";
    public const string ModuleUrl = "../lm-platform.js";
    public const string FontContentProperty = "content";

    [JSImport("canSend", ModuleName)]
    internal static partial bool CanSend();

    [JSImport("send", ModuleName)]
    internal static partial Task SendAsync(string title, string url);

    [JSImport("canSendPictures", ModuleName)]
    internal static partial bool CanSendPictures();

    /// <summary>Opens the menu for sharing, or saves the picture where the browser has none for files.</summary>
    [JSImport("deliverPicture", ModuleName)]
    internal static partial Task DeliverPictureAsync(string name, byte[] content);

    [JSImport("canKeepScreenOn", ModuleName)]
    internal static partial bool CanKeepScreenOn();

    [JSImport("keepScreenOn", ModuleName)]
    internal static partial void KeepScreenOn(bool isOn);

    /// <summary>Loads a file of the folder "fonts", which holds its bytes in <see cref="FontContentProperty"/>.</summary>
    [JSImport("loadFont", ModuleName)]
    internal static partial Task<JSObject> LoadFontAsync(string file);
}
