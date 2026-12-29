using Avalonia.Platform.Storage;

using Listomato.Service.TopLevelServ;

namespace Listomato.Service.PictureServ;

/// <summary>Asks where to save a picture, for desktops.</summary>
public sealed class SavingPictureService : IPictureService
{
    public bool CanSend => false;

    private readonly ITopLevelProvider _topLevelProvider;

    public SavingPictureService(ITopLevelProvider topLevelProvider)
    {
        _topLevelProvider = topLevelProvider;
    }

    public async Task DeliverAsync(string fileName, byte[] png)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(png);

        var options = new FilePickerSaveOptions { SuggestedFileName = fileName, DefaultExtension = Path.GetExtension(fileName), FileTypeChoices = [FilePickerFileTypes.ImagePng] };
        if (await _topLevelProvider.GetTopLevel().StorageProvider.SaveFilePickerAsync(options) is not { } file)
            return;

        await using var stream = await file.OpenWriteAsync();
        await stream.WriteAsync(png);
    }
}
