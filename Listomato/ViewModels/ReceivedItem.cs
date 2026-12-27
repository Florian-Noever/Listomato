using Avalonia.Media;

namespace Listomato.ViewModels;

/// <summary>An item of a list that someone has sent.</summary>
public sealed record ReceivedItem(string Name, string? AmountText, IImage? Icon);
