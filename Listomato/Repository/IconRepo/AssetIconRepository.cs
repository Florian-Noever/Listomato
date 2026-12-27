using System.Text.Json;

using Avalonia.Platform;

using Listomato.Data.Icons;

namespace Listomato.Repository.IconRepo;

public sealed class AssetIconRepository : IIconRepository
{
    private const string Extension = ".json";

    private static readonly Uri _folder = new("avares://Listomato/Assets/Icons/");

    public IReadOnlyList<string> Names { get; } = [.. AssetLoader.GetAssets(_folder, baseUri: null).Select(asset => Path.GetFileNameWithoutExtension(asset.AbsolutePath)).Order(StringComparer.Ordinal)];

    public IReadOnlyList<IconLayer>? Find(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var source = new Uri(_folder, name + Extension);
        if (!AssetLoader.Exists(source))
            return null;

        using var stream = AssetLoader.Open(source);
        return JsonSerializer.Deserialize(stream, IconJsonContext.Default.IconLayerArray);
    }
}
