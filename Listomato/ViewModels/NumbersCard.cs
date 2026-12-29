namespace Listomato.ViewModels;

public sealed record NumbersCard(string Count, string CountLabel, IReadOnlyList<YearFact> Facts) : StoryCard(IsColorful: false);
