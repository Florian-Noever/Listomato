namespace Listomato.Core.Data.Vocabulary;

/// <summary>The document that holds what the app has learned from the user.</summary>
public sealed record PersonalVocabulary : IStoredDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    /// <summary>The two-letter code of the language the app had when the names were written; null when it is not known.</summary>
    public string? Language { get; init; }

    public IReadOnlyList<PersonalWord> Words { get; init; } = [];
}
