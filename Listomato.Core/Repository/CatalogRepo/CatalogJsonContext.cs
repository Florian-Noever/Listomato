using System.Text.Json.Serialization;

using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Repository.CatalogRepo;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(Dictionary<string, ArticleEntry>))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(LanguageRules))]
[JsonSerializable(typeof(ShareNumbers))]
[JsonSerializable(typeof(AmountRules))]
internal sealed partial class CatalogJsonContext : JsonSerializerContext;
