namespace Listomato.Core.Data.Settings;

/// <summary>What the user has set, and what the app remembers about how it is used.</summary>
public sealed record AppSettings : IStoredDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>Whether clear typing mistakes are corrected when an entry is added.</summary>
    public bool CorrectsMistakes { get; init; } = true;

    /// <summary>Whether the user has edited or deleted an item before, so that the list no longer has to explain how.</summary>
    public bool KnowsItemActions { get; init; }
}
