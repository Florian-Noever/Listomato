namespace Listomato.Core.Data.Review;

/// <summary>How far an achievement has come in a year.</summary>
public sealed record AchievementProgress(Achievement Achievement, int Count)
{
    public bool IsReached => Count >= Achievement.Goal;

    /// <summary>The part of the goal that was done, which can be more than all of it.</summary>
    public double Share => (double)Count / Achievement.Goal;
}
