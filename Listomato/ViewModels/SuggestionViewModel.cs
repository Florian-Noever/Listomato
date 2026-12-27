using Avalonia.Media;

namespace Listomato.ViewModels;

/// <summary>An entry that a tap adds.</summary>
/// <param name="Name">What to buy.</param>
/// <param name="Text">The entry, together with the amount that was typed.</param>
/// <param name="Icon">Its symbol; null when it was not recognized.</param>
/// <param name="IsListed">Whether the list has it already.</param>
public sealed record SuggestionViewModel(string Name, string Text, IImage? Icon, bool IsListed);
