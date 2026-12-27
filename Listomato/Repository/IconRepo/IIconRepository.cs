using Listomato.Data.Icons;

namespace Listomato.Repository.IconRepo;

/// <summary>Reads the drawing data of the product icons the app ships.</summary>
public interface IIconRepository
{
    /// <summary>The names of all icons.</summary>
    IReadOnlyList<string> Names { get; }

    /// <summary>The shapes of an icon by its name, such as "tomato"; null when there is no such icon.</summary>
    IReadOnlyList<IconLayer>? Find(string name);
}
