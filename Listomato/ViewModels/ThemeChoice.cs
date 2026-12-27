using Listomato.Core.Data.Settings;

namespace Listomato.ViewModels;

/// <summary>A theme the user can choose, with its name in the language of the app.</summary>
public sealed record ThemeChoice(AppTheme Value, string Name);
