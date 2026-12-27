using System.Text.Json.Serialization.Metadata;

using Listomato.Core.Data;

namespace Listomato.Core.Repository.DocumentRepo;

/// <summary>How a document is stored.</summary>
/// <param name="Key">The key the storage keeps it under.</param>
/// <param name="Type">How it is written as JSON.</param>
/// <param name="SchemaVersion">The newest version of its format that this app can read.</param>
internal sealed record DocumentFormat<T>(string Key, JsonTypeInfo<T> Type, int SchemaVersion) where T : class, IStoredDocument;
