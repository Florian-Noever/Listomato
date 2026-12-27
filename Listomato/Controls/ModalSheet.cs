using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

using Material3.Avalonia.Controls;

namespace Listomato.Controls;

/// <summary>A bottom sheet that takes the keyboard focus while it is open, and that the back button of the system closes.</summary>
public sealed class ModalSheet : BottomSheet
{
    public static readonly StyledProperty<ICommand?> BackCommandProperty = AvaloniaProperty.Register<ModalSheet, ICommand?>(nameof(BackCommand));

    private TopLevel? _root;
    private IInputElement? _focusedBefore;

    public ModalSheet()
    {
        FocusAdorner = null;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
    }

    /// <summary>What the back button does instead of closing the sheet, as long as it can be executed.</summary>
    public ICommand? BackCommand
    {
        get => GetValue(BackCommandProperty);
        set => SetValue(BackCommandProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(BottomSheet);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _root = TopLevel.GetTopLevel(this);
        _root?.BackRequested += OnBackRequested;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _root?.BackRequested -= OnBackRequested;
        _root = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != IsOpenProperty)
            return;

        Focusable = IsOpen;
        if (IsOpen)
        {
            _focusedBefore = _root?.FocusManager?.GetFocusedElement();
            Focus();
        }
        else
        {
            _focusedBefore?.Focus();
            _focusedBefore = null;
        }
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (!IsOpen || e.Handled)
            return;

        if (BackCommand?.CanExecute(null) == true)
            BackCommand.Execute(null);
        else
            SetCurrentValue(IsOpenProperty, false);
        e.Handled = true;
    }
}
