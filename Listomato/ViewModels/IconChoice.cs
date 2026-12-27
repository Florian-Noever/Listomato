using Avalonia.Media;

using Listomato.Service.IconServ;

namespace Listomato.ViewModels;

/// <summary>A symbol the user can choose for an item. Its image is read only when it is shown.</summary>
public sealed record IconChoice(string Name, IIconService Icons)
{
    public IImage? Image => Icons.GetImage(Name);
}
