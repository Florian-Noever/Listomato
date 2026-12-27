using Android.Content;

using Listomato.Service.SendServ;

namespace Listomato.Android.Service;

internal sealed class AndroidSendService : ISendService
{
    private const string TextType = "text/plain";

    public bool IsSupported => true;

    public Task SendAsync(string title, string link)
    {
        var intent = new Intent(Intent.ActionSend).SetType(TextType)?.PutExtra(Intent.ExtraSubject, title)?.PutExtra(Intent.ExtraText, link);
        MainActivity.Current?.StartActivity(Intent.CreateChooser(intent, title));
        return Task.CompletedTask;
    }
}
