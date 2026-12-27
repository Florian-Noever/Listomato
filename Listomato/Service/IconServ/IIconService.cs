using Avalonia.Media;

namespace Listomato.Service.IconServ;

/// <summary>Draws the product icons.</summary>
public interface IIconService
{
    /// <summary>The image of an icon by its name, shared by everything that shows it; null when there is no such icon.</summary>
    IImage? GetImage(string name);
}
