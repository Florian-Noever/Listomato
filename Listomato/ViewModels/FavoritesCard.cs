namespace Listomato.ViewModels;

public sealed record FavoritesCard(string Title, IReadOnlyList<FavoriteRow> Favorites) : StoryCard(IsColorful: false);
