namespace Listomato.ViewModels;

/// <summary>A language the user can choose; without a code it is the one of the device.</summary>
public sealed record LanguageChoice(string? Code, string Name);
