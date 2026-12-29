using Listomato.Service.PictureServ;

namespace Listomato.Tests;

internal sealed class RecordingPictureService : IPictureService
{
    public List<(string FileName, byte[] Png)> Pictures { get; } = [];

    public bool CanSend => true;

    public Task DeliverAsync(string fileName, byte[] png)
    {
        Pictures.Add((fileName, png));
        return Task.CompletedTask;
    }
}
