using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Listomato.Accents;

/// <summary>The sizes of the roomy density, added over the styles of the app while it is chosen.</summary>
public sealed partial class RoomyStyles : Styles
{
    public RoomyStyles() => AvaloniaXamlLoader.Load(this);
}
