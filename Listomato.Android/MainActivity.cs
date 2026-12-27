using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;

using Avalonia.Android;

namespace Listomato.Android;

// The name is fixed because Android drops the icon from the home screen when it changes.
[Activity(
    Name = "io.github.florian_noever.listomato.MainActivity",
    Theme = "@style/Theme.Listomato",
    Icon = "@mipmap/ic_launcher",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout
        | ConfigChanges.UiMode | ConfigChanges.Density)]
[IntentFilter([Intent.ActionView], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable], DataScheme = "https", DataHost = "florian-noever.github.io", DataPathPrefix = "/Listomato", AutoVerify = true)]
[IntentFilter([Intent.ActionSend], Categories = [Intent.CategoryDefault], DataMimeType = "text/plain")]
public sealed class MainActivity : AvaloniaMainActivity
{
    /// <summary>The activity that is shown; null while there is none.</summary>
    internal static MainActivity? Current { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;
        base.OnCreate(savedInstanceState);
        if (savedInstanceState is null)
            Receive(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Receive(intent);
    }

    /// <summary>
    /// Keeps the back key from the views, where Avalonia takes it for Escape. As it is a request to go back here as well, it would
    /// close a sheet and leave the app at once.
    /// </summary>
    public override bool DispatchKeyEvent(KeyEvent? e)
        => e?.KeyCode == Keycode.Back ? e.Dispatch(this, Window?.DecorView.KeyDispatcherState, this) : base.DispatchKeyEvent(e);

    /// <summary>Writes what is waiting to be stored, as Android may end the app at any time once it is in the background.</summary>
    protected override void OnStop()
    {
        App.FlushStoredStateAsync().GetAwaiter().GetResult();
        base.OnStop();
    }

    protected override void OnDestroy()
    {
        if (Current == this)
            Current = null;
        base.OnDestroy();
    }

    /// <summary>Takes over a link to a list, or text that another app shares. Android repeats the last intent when the app is opened from the recent ones.</summary>
    private static void Receive(Intent? intent)
    {
        if (intent is null || intent.Flags.HasFlag(ActivityFlags.LaunchedFromHistory))
            return;

        var text = intent.Action switch
        {
            Intent.ActionView => intent.DataString,
            Intent.ActionSend => intent.GetStringExtra(Intent.ExtraText),
            _ => null,
        };
        if (!string.IsNullOrWhiteSpace(text))
            App.Receive(text);
    }
}
