namespace Listomato.Core.Data.Settings;

/// <summary>What the user has set, and what the app remembers about how it is used.</summary>
public sealed record AppSettings : IStoredDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>The code of the language, such as "de" or "pt-BR"; null for the one of the device.</summary>
    public string? Language { get; init; }

    public AppTheme Theme { get; init; }

    public UiDensity Density { get; init; } = UiDensity.Roomy;

    /// <summary>Whether the screen stays on while the app is open.</summary>
    public bool KeepsScreenOn { get; init; }

    /// <summary>Whether clear typing mistakes are corrected when an entry is added.</summary>
    public bool CorrectsMistakes { get; init; } = true;

    /// <summary>Whether the desktop app looks for a newer release when it starts and tells about it.</summary>
    public bool ChecksForUpdates { get; init; } = true;

    /// <summary>Whether a copy installed with the Windows setup downloads a newer release by itself and installs it when the app closes.</summary>
    public bool InstallsUpdates { get; init; } = true;

    /// <summary>Whether the app shows the review of the year and the achievements. What they are made of is remembered in any case.</summary>
    public bool ShowsYearReview { get; init; }

    /// <summary>The last year whose review the app has pointed out.</summary>
    public int? AnnouncedReview { get; init; }

    /// <summary>Whether the user has edited or deleted an item before, so that the list no longer has to explain how.</summary>
    public bool KnowsItemActions { get; init; }
}
