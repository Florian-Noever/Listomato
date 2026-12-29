using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Listomato.Tests;

/// <summary>Uses controls the way a user does, in whichever window or popup they are shown.</summary>
internal static class HeadlessInput
{
    private const int SwipeSteps = 8;

    private static readonly TimeSpan _swipeStepTime = TimeSpan.FromMilliseconds(15);
    private static readonly TimeSpan _slowSwipeStepTime = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan _settleTime = TimeSpan.FromMilliseconds(250);

    /// <summary>Presses and releases the left mouse button over the middle of a control, then lets the app react.</summary>
    public static void Click(Control control)
    {
        var (root, center) = Locate(control);
        root.MouseDown(center, MouseButton.Left);
        root.MouseUp(center, MouseButton.Left);
        Render();
    }

    /// <summary>Triggers a button the way a screen reader does, which also works while the button is still moving.</summary>
    public static void Invoke(Button button)
    {
        ((IInvokeProvider)ControlAutomationPeer.CreatePeerForElement(button)).Invoke();
        Render();
    }

    /// <summary>Types into whatever has the focus, then lets the app react.</summary>
    public static void Type(TopLevel root, string text)
    {
        root.KeyTextInput(text);
        Render();
    }

    public static void Press(TopLevel root, PhysicalKey key)
    {
        root.KeyPressQwerty(key, RawInputModifiers.None);
        root.KeyReleaseQwerty(key, RawInputModifiers.None);
        Render();
    }

    public static void RightClick(Control control)
    {
        var (root, center) = Locate(control);
        root.MouseDown(center, MouseButton.Right);
        root.MouseUp(center, MouseButton.Right);
        Render();
    }

    /// <summary>Moves a finger from the middle of a control by the given distance, lifts it, and waits until the control has settled.</summary>
    public static async Task SwipeAsync(Control control, Vector distance, bool isSlow = false, int steps = SwipeSteps)
    {
        var (root, start) = Locate(control);
        var finger = root.TouchBegin(start);
        for (var step = 1; step <= steps; step++)
        {
            root.TouchMove(finger, start + distance * step / steps);
            await Task.Delay(isSlow ? _slowSwipeStepTime : _swipeStepTime);
            Render();
        }

        root.TouchEnd(finger, start + distance);
        await Task.Delay(Application.Current?.PlatformSettings?.HoldWaitDuration ?? TimeSpan.Zero);
        await SettleAsync();
    }

    /// <summary>Holds a finger on the middle of a control, then lifts it.</summary>
    public static async Task HoldAsync(Control control, TimeSpan duration)
    {
        var (root, center) = Locate(control);
        var finger = root.TouchBegin(center);
        await Task.Delay(duration);
        Render();
        root.TouchEnd(finger, center);
        Render();
    }

    /// <summary>Waits for short animations and timers.</summary>
    public static async Task SettleAsync()
    {
        await Task.Delay(_settleTime);
        Render();
    }

    public static void Render()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    private static (TopLevel Root, Point Center) Locate(Control control)
    {
        var root = TopLevel.GetTopLevel(control);
        Assert.NotNull(root);
        var center = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), root);
        Assert.NotNull(center);
        return (root, center.Value);
    }
}
