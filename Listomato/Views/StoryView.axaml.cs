using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Listomato.Controls;
using Listomato.ViewModels;

namespace Listomato.Views;

/// <summary>Shows the cards of a story in front of everything else. A tap or a swipe leads to the next one, or back.</summary>
public sealed partial class StoryView : UserControl
{
    private const string FloatingClass = "floating";
    private const string SharedClass = "shared";
    private const double SwipeDistance = 40;
    private const double PictureScale = 3;
    private const double UnscaledDpi = 96;

    private TopLevel? _root;
    private bool _isSharing;

    public StoryView()
    {
        InitializeComponent();
        var swipes = new SwipeRecognizer();
        swipes.Ended += OnSwiped;
        Stage.GestureRecognizers.Add(swipes);
    }

    private StoryViewModel? Story => DataContext as StoryViewModel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _root = TopLevel.GetTopLevel(this);
        _root?.BackRequested += OnBackRequested;
        Dispatcher.UIThread.Post(() => Focus());
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _root?.BackRequested -= OnBackRequested;
        _root = null;
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Stage.Classes.Set(FloatingClass, e.NewSize.Width > Stage.MaxWidth);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var isMirrored = FlowDirection == FlowDirection.RightToLeft;
        e.Handled = e.Handled || e.Key switch
        {
            Key.Right => Go(isForward: !isMirrored),
            Key.Left => Go(isForward: isMirrored),
            Key.Escape => Close(),
            _ => false,
        };
    }

    private void OnSwiped(double distance, double speed)
    {
        if (Math.Abs(distance) >= SwipeDistance)
            Go(isForward: distance < 0);
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e) => e.Handled = e.Handled || Close();

    private async void OnShare(object? sender, RoutedEventArgs e)
    {
        if (_isSharing || Story is not { } story || this.GetVisualDescendants().OfType<SummaryPictureView>().LastOrDefault() is not { } picture)
            return;

        _isSharing = true;
        try
        {
            await story.ShareAsync(await DrawAsync(picture));
        }
        finally
        {
            _isSharing = false;
        }
    }

    private bool Go(bool isForward)
    {
        var command = isForward ? Story?.GoOnCommand : Story?.GoBackCommand;
        if (command?.CanExecute(null) == true)
            command.Execute(null);
        return true;
    }

    private bool Close()
    {
        Story?.CloseCommand.Execute(null);
        return true;
    }

    /// <summary>Draws the picture as a PNG, sharp enough for the screens of others.</summary>
    private static async Task<byte[]> DrawAsync(SummaryPictureView picture)
    {
        using var bitmap = new RenderTargetBitmap(PixelSize.FromSize(picture.Bounds.Size, PictureScale), new Vector(UnscaledDpi, UnscaledDpi) * PictureScale);
        picture.Classes.Add(SharedClass);
        bitmap.Render(picture);
        picture.Classes.Remove(SharedClass);
        return await Task.Run(() => Encode(bitmap));
    }

    private static byte[] Encode(Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Save(stream, PngBitmapEncoderOptions.Default);
        return stream.ToArray();
    }
}
