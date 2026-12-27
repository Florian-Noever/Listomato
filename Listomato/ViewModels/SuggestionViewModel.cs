using Avalonia.Media;

namespace Listomato.ViewModels;

/// <summary>A word that completes what was typed.</summary>
/// <param name="Name">The word.</param>
/// <param name="Icon">The symbol of its article.</param>
/// <param name="IsListed">Whether the list has it already.</param>
public sealed record SuggestionViewModel(string Name, IImage? Icon, bool IsListed);
