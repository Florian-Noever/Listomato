using System.Runtime.InteropServices.JavaScript;

namespace Listomato.Browser.Interop;

internal static partial class KeyboardInterop
{
    public const string ModuleName = "lm-keyboard";
    public const string ModuleUrl = "../lm-keyboard.js";

    [JSImport("finishWord", ModuleName)]
    internal static partial void FinishWord();
}
