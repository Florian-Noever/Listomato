using Listomato.Service.BrowserServ;

namespace Listomato.Tests;

internal sealed class RecordingBrowserService : IBrowserService
{
    public List<Uri> Pages { get; } = [];

    public Task OpenAsync(Uri page)
    {
        Pages.Add(page);
        return Task.CompletedTask;
    }
}
