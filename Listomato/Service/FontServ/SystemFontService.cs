namespace Listomato.Service.FontServ;

/// <summary>Leaves everything to the fonts of the device, which has them for all languages it supports.</summary>
internal sealed class SystemFontService : IFontService
{
    public event Action? Changed
    {
        add { }
        remove { }
    }

    public Task PrepareAsync(string languageCode) => Task.CompletedTask;
}
