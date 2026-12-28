using Listomato.Core.Data.Settings;

namespace Listomato.ViewModels;

/// <summary>A density the user can choose, with its name in the language of the app.</summary>
public sealed record DensityChoice(UiDensity Value, string Name);
