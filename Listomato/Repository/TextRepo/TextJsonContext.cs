using System.Text.Json.Serialization;

using Listomato.Data;

namespace Listomato.Repository.TextRepo;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AppTexts))]
internal sealed partial class TextJsonContext : JsonSerializerContext;
