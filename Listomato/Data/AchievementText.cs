namespace Listomato.Data;

/// <summary>What the app says about an achievement.</summary>
/// <param name="Name">What it is called.</param>
/// <param name="Goal">What it takes, with the number the catalogue has for it.</param>
public sealed record AchievementText(string Name, string Goal);
