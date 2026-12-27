using System.Text.Json.Serialization;

using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Settings;

namespace Listomato.Core.Repository.DocumentRepo;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(ShoppingListFile))]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class DocumentJsonContext : JsonSerializerContext;
