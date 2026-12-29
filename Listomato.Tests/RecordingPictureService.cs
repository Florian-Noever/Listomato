using Listomato.Service.PictureServ;

namespace Listomato.Tests;

internal sealed class RecordingPictureService : IPictureService
{
    private readonly TaskCompletionSource _delivery = new();

    public List<(string FileName, byte[] Png)> Pictures { get; } = [];

    /// <summary>Ends when the first picture has arrived.</summary>
    public Task Delivery => _delivery.Task;

    /// <summary>The menu of the system, which ends when it closes.</summary>
    public Task Menu { get; set; } = Task.CompletedTask;

    public bool CanSend => true;

    public Task DeliverAsync(string fileName, byte[] png)
    {
        Pictures.Add((fileName, png));
        _delivery.TrySetResult();
        return Menu;
    }
}
