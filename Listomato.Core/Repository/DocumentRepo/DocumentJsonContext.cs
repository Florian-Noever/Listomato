using System.Text.Json.Serialization;

using Listomato.Core.Data.History;
using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Settings;
using Listomato.Core.Data.Vocabulary;

namespace Listomato.Core.Repository.DocumentRepo;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(ShoppingListFile))]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(PersonalVocabulary))]
[JsonSerializable(typeof(PurchaseHistory))]
internal sealed partial class DocumentJsonContext : JsonSerializerContext;
