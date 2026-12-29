using System.Text.Json.Serialization;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Review;

namespace Listomato.Core.Repository.CatalogRepo;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(Dictionary<string, ArticleEntry>))]
[JsonSerializable(typeof(Dictionary<string, int>))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(string[][]))]
[JsonSerializable(typeof(LanguageInfo[]))]
[JsonSerializable(typeof(LanguageRules))]
[JsonSerializable(typeof(ShareNumbers))]
[JsonSerializable(typeof(AmountRules))]
[JsonSerializable(typeof(Achievement[]))]
internal sealed partial class CatalogJsonContext : JsonSerializerContext;
