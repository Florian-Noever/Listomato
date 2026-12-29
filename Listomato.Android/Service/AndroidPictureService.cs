using Android.Content;

using AndroidX.Core.Content;

using Listomato.Service.PictureServ;

namespace Listomato.Android.Service;

internal sealed class AndroidPictureService : IPictureService
{
    private const string PictureType = "image/png";

    /// <summary>The provider in the manifest, and the folder it gives access to.</summary>
    private const string Authority = "io.github.florian_noever.listomato.pictures";
    private const string FolderName = "pictures";

    public bool CanSend => true;

    public async Task DeliverAsync(string fileName, byte[] png)
    {
        if (MainActivity.Current is not { CacheDir.AbsolutePath: { } cache } activity)
            return;

        var path = Path.Combine(Directory.CreateDirectory(Path.Combine(cache, FolderName)).FullName, fileName);
        await File.WriteAllBytesAsync(path, png);

        var picture = FileProvider.GetUriForFile(activity, Authority, new Java.IO.File(path));
        var intent = new Intent(Intent.ActionSend).SetType(PictureType)?.PutExtra(Intent.ExtraStream, picture)?.AddFlags(ActivityFlags.GrantReadUriPermission);
        intent?.ClipData = ClipData.NewRawUri(fileName, picture);
        activity.StartActivity(Intent.CreateChooser(intent, fileName));
    }
}
