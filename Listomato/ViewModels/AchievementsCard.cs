namespace Listomato.ViewModels;

public sealed record AchievementsCard(string Title, string CountText, IReadOnlyList<AchievementRow> Achievements) : StoryCard(IsColorful: false);
