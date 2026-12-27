using System.Text.Json.Serialization;

using Listomato.Core.Data.Lists;

namespace Listomato.Core.Repository.ShoppingListRepo;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ShoppingListFile))]
internal sealed partial class ShoppingListJsonContext : JsonSerializerContext;
