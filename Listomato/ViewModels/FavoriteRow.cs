using Avalonia.Media;

namespace Listomato.ViewModels;

/// <summary>Something that was bought often.</summary>
public sealed record FavoriteRow(string Rank, IImage? Icon, string Name, string CountText);
