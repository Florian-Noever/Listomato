using Listomato.Core.Data.Settings;

namespace Listomato.Service.DensityServ;

/// <summary>Sizes the rows and controls of the whole app for the chosen density.</summary>
public interface IDensityService
{
    void Apply(UiDensity density);
}
