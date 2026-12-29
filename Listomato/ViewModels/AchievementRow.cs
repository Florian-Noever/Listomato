using Avalonia.Media;

namespace Listomato.ViewModels;

/// <summary>An achievement and how far it has come.</summary>
/// <param name="Icon">Its symbol.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Goal">What it takes, such as "10 Einkäufe vor 9 Uhr".</param>
/// <param name="IsReached">Whether that was done.</param>
/// <param name="Share">How much of it was done, up to 1.</param>
/// <param name="CountText">How much of it was done, such as "7/10".</param>
public sealed record AchievementRow(IImage? Icon, string Name, string Goal, bool IsReached, double Share, string CountText);
