using System.Text.Json;

using Avalonia.Platform;

using Listomato.Data.Icons;

namespace Listomato.Repository.IconRepo;

public sealed class AssetIconRepository : IIconRepository
{
    private static readonly Uri _source = new("avares://Listomato/Assets/Icons/products.json");

    private readonly Lazy<JsonDocument> _icons = new(Load);

    public IReadOnlyList<IconLayer>? Find(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return _icons.Value.RootElement.TryGetProperty(name, out var layers) ? layers.Deserialize(IconJsonContext.Default.IconLayerArray) : null;
    }

    private static JsonDocument Load()
    {
        using var stream = AssetLoader.Open(_source);
        return JsonDocument.Parse(stream);
    }
}
