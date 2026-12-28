using Avalonia;

using Listomato.Accents;
using Listomato.Core.Data.Settings;

namespace Listomato.Service.DensityServ;

public sealed class DensityService : IDensityService
{
    public void Apply(UiDensity density)
    {
        if (Application.Current?.Styles is not { } styles)
            return;

        var roomyStyles = styles.OfType<RoomyStyles>().FirstOrDefault();
        if (density == UiDensity.Roomy && roomyStyles is null)
            styles.Add(new RoomyStyles());
        else if (density != UiDensity.Roomy && roomyStyles is not null)
            styles.Remove(roomyStyles);
    }
}
