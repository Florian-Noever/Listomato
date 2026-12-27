namespace Listomato.Core.Data.Vocabulary;

/// <summary>The document that holds what the app has learned from the user.</summary>
public sealed record PersonalVocabulary : IStoredDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public IReadOnlyList<PersonalWord> Words { get; init; } = [];
}
