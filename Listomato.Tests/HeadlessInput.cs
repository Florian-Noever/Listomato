using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Listomato.Tests;

/// <summary>Clicks controls the way a user does, in whichever window or popup they are shown.</summary>
internal static class HeadlessInput
{
    /// <summary>Presses and releases the left mouse button over the middle of a control, then lets the app react.</summary>
    public static void Click(Control control)
    {
        var root = TopLevel.GetTopLevel(control);
        Assert.NotNull(root);
        var center = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), root);
        Assert.NotNull(center);

        root.MouseDown(center.Value, MouseButton.Left);
        root.MouseUp(center.Value, MouseButton.Left);
        Render();
    }

    /// <summary>Types into whatever has the focus, then lets the app react.</summary>
    public static void Type(TopLevel root, string text)
    {
        root.KeyTextInput(text);
        Render();
    }

    public static void PressEnter(TopLevel root)
    {
        root.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        root.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Render();
    }

    public static void Render()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
