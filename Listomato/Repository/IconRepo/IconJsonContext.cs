using System.Text.Json.Serialization;

using Listomato.Data.Icons;

namespace Listomato.Repository.IconRepo;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(IconLayer[]))]
internal sealed partial class IconJsonContext : JsonSerializerContext;
