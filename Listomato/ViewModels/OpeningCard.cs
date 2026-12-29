using Avalonia.Media;

namespace Listomato.ViewModels;

/// <summary>Names the year among the symbols of what was bought most.</summary>
public sealed record OpeningCard(string Title, string Year, string Subtitle, IReadOnlyList<IImage?> Icons) : StoryCard(IsColorful: true);
