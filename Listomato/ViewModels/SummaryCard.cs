using Avalonia.Media;

namespace Listomato.ViewModels;

/// <summary>Sums up the year on a picture that can be shared.</summary>
public sealed record SummaryCard(string Title, string Year, IReadOnlyList<YearFact> Facts, IReadOnlyList<IImage?> Icons, IImage? AppIcon) : StoryCard(IsColorful: true);
