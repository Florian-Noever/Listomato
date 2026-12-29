using Avalonia.Media;

namespace Listomato.ViewModels;

/// <summary>A number or a word that tells something about a year.</summary>
public sealed record YearFact(IImage? Icon, string Label, string Value);
