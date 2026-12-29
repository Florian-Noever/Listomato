namespace Listomato.Core.Data.Review;

/// <summary>How far an achievement has come in a year.</summary>
public sealed record AchievementProgress(Achievement Achievement, int Count)
{
    public bool IsReached => Count >= Achievement.Goal;
}
