using System.Globalization;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;

namespace Listomato.Data;

/// <summary>Everything the app says in one language.</summary>
public sealed record AppTexts
{
    private const string CountSeparator = " · ";

    /// <summary>What a list without a name of its own is called.</summary>
    public required string ListName { get; init; }

    public required string OpenCount { get; init; }
    public required string DoneCount { get; init; }
    public required string DoneSection { get; init; }
    public required string EmptyList { get; init; }
    public required string AddHint { get; init; }
    public required string Add { get; init; }
    public required string AlreadyListed { get; init; }
    public required string AmountChanged { get; init; }
    public required string Corrected { get; init; }
    public required string ItemActionsHint { get; init; }
    public required string ClearDone { get; init; }
    public required string ItemRemoved { get; init; }
    public required string ItemsRemoved { get; init; }
    public required string Undo { get; init; }
    public required string EditItem { get; init; }
    public required string ItemName { get; init; }
    public required string ItemAmount { get; init; }
    public required string ItemUnit { get; init; }
    public required string NoUnit { get; init; }
    public required string ItemDepartment { get; init; }
    public required string ChooseIcon { get; init; }
    public required string SearchIcon { get; init; }
    public required string AutomaticIcon { get; init; }
    public required string Back { get; init; }
    public required string Save { get; init; }
    public required string Delete { get; init; }
    public required string Lists { get; init; }
    public required string NewList { get; init; }
    public required string EditList { get; init; }
    public required string ListNameHint { get; init; }
    public required string ListRemoved { get; init; }
    public required string ShareList { get; init; }
    public required string ShareHint { get; init; }
    public required string CopyLink { get; init; }
    public required string LinkCopied { get; init; }
    public required string Send { get; init; }
    public required string SharedList { get; init; }
    public required string AddToList { get; init; }
    public required string AddAsNewList { get; init; }
    public required string LinkDamaged { get; init; }
    public required string LinkTooNew { get; init; }
    public required string Settings { get; init; }
    public required string Language { get; init; }
    public required string SystemLanguage { get; init; }
    public required string Theme { get; init; }
    public required string SystemTheme { get; init; }
    public required string LightTheme { get; init; }
    public required string DarkTheme { get; init; }
    public required string Density { get; init; }
    public required string CompactDensity { get; init; }
    public required string RoomyDensity { get; init; }
    public required string CorrectsMistakes { get; init; }
    public required string CorrectsMistakesHint { get; init; }
    public required string KeepsScreenOn { get; init; }
    public required string KeepsScreenOnHint { get; init; }
    public required string YearReview { get; init; }
    public required string YearReviewHint { get; init; }
    public required string ShoppingYear { get; init; }
    public required string EmptyYear { get; init; }
    public required string WatchReview { get; init; }
    public required string ReviewReady { get; init; }
    public required string Watch { get; init; }
    public required string ReviewIntro { get; init; }
    public required string ItemsBought { get; init; }
    public required string Trips { get; init; }
    public required string ItemsPerTrip { get; init; }
    public required string UsualDay { get; init; }
    public required string UsualTime { get; init; }
    public required string DifferentItems { get; init; }
    public required string Favorites { get; init; }
    public required string Achievements { get; init; }
    public required string MyShoppingYear { get; init; }
    public required string SharePicture { get; init; }
    public required string Next { get; init; }
    public required string Close { get; init; }
    public required string ClearHistory { get; init; }
    public required string HistoryCleared { get; init; }
    public required string UnexpectedError { get; init; }
    public required string ChecksForUpdates { get; init; }
    public required string ChecksForUpdatesHint { get; init; }
    public required string InstallsUpdates { get; init; }
    public required string InstallsUpdatesHint { get; init; }
    public required string CheckNow { get; init; }
    public required string CheckingForUpdates { get; init; }
    public required string NewestVersion { get; init; }
    public required string UpdateAvailable { get; init; }
    public required string OpenRelease { get; init; }
    public required string DownloadingUpdate { get; init; }
    public required string UpdateReady { get; init; }
    public required string UpdateInstallsOnClose { get; init; }
    public required string Restart { get; init; }
    public required string UpdateCheckFailed { get; init; }
    public required string UpdateDownloadFailed { get; init; }
    public required string Version { get; init; }
    public required string SendFeedback { get; init; }
    public required string SendFeedbackHint { get; init; }
    public required string PrivacyPolicy { get; init; }
    public required string Licences { get; init; }
    public required string OpenFoodFactsNotice { get; init; }
    public required IReadOnlyDictionary<Department, string> Departments { get; init; }
    public required IReadOnlyDictionary<DayOfWeek, string> Weekdays { get; init; }

    /// <summary>The texts of the achievements by their ids.</summary>
    public required IReadOnlyDictionary<string, AchievementText> AchievementTexts { get; init; }

    public string GetName(ShoppingList list) => list.Name ?? ListName;

    /// <summary>Tells how much of a list is open and done, such as "8 offen · 2 erledigt".</summary>
    public string DescribeCounts(ShoppingList list)
    {
        var done = list.Items.Count(item => item.IsChecked);
        var open = Fill(OpenCount, list.Items.Count - done);
        return done == 0 ? open : open + CountSeparator + Fill(DoneCount, done);
    }

    /// <summary>Puts values in place of the "{0}" and "{1}" of a text.</summary>
    public static string Fill(string text, params object?[] values) => string.Format(CultureInfo.CurrentCulture, text, values);
}
