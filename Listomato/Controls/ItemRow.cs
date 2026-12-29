using System.Diagnostics;
using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media.Transformation;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Listomato.Controls;

/// <summary>
/// A row of the list, which is one check box. Swiping it to the left deletes it. Swiping it to the right, holding it or a right click
/// edits it. In languages that are read from right to left it is the other way round. On a keyboard, Delete and F2 do the same.
/// </summary>
[TemplatePart(FrontPart, typeof(Control))]
[PseudoClasses(SwipingLeft, SwipingRight)]
public sealed class ItemRow : CheckBox
{
    public static readonly StyledProperty<ICommand?> DeleteCommandProperty = AvaloniaProperty.Register<ItemRow, ICommand?>(nameof(DeleteCommand));
    public static readonly StyledProperty<ICommand?> EditCommandProperty = AvaloniaProperty.Register<ItemRow, ICommand?>(nameof(EditCommand));
    public static readonly StyledProperty<TimeSpan> HoldTimeProperty = AvaloniaProperty.Register<ItemRow, TimeSpan>(nameof(HoldTime), TimeSpan.FromMilliseconds(500));

    private const string FrontPart = "PART_Front";
    private const string SwipingLeft = ":swiping-left";
    private const string SwipingRight = ":swiping-right";
    private const double SwipeShare = 0.4;
    private const double FlingSpeed = 900;

    private static readonly TimeSpan _slideTime = TimeSpan.FromMilliseconds(150);

    private Control? _front;
    private bool _ignoresClick;
    private bool _isSwiped;
    private long _pressedAt;

    public ItemRow()
    {
        var swipe = new SwipeRecognizer();
        swipe.Moved += OnSwiped;
        swipe.Ended += OnSwipeEnded;
        swipe.Canceled += PutFrontBack;
        GestureRecognizers.Add(swipe);
        ContextRequested += OnContextRequested;
    }

    public ICommand? DeleteCommand
    {
        get => GetValue(DeleteCommandProperty);
        set => SetValue(DeleteCommandProperty, value);
    }

    public ICommand? EditCommand
    {
        get => GetValue(EditCommandProperty);
        set => SetValue(EditCommandProperty, value);
    }

    /// <summary>How long a press has to last at least to edit the item.</summary>
    public TimeSpan HoldTime
    {
        get => GetValue(HoldTimeProperty);
        set => SetValue(HoldTimeProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _front = e.NameScope.Find<Control>(FrontPart);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        _ignoresClick = _isSwiped = false;
        _pressedAt = Stopwatch.GetTimestamp();
        base.OnPointerPressed(e);
    }

    protected override void OnClick()
    {
        if (!_ignoresClick)
            base.OnClick();
        _ignoresClick = false;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        _isSwiped = false;
        if (e.Key == Key.Delete)
        {
            FocusNeighbor();
            Delete();
            e.Handled = true;
        }
        else if (e.Key == Key.F2)
        {
            Edit();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        e.Handled = true;
        // A press counts as held once it is old enough, even when it has become a swipe or is over by then.
        if (_isSwiped)
            return;

        if (IsPressed)
            DispatcherTimer.RunOnce(EditWhenStillPressed, TimeSpan.FromTicks(Math.Max(0, (HoldTime - Stopwatch.GetElapsedTime(_pressedAt)).Ticks)));
        else
            Edit();
    }

    /// <summary>Edits the item unless it was let go meanwhile. Browsers count a press as held so early that slow taps would be, too.</summary>
    private void EditWhenStillPressed()
    {
        if (!IsPressed || _isSwiped)
            return;

        _ignoresClick = true;
        Edit();
    }

    private void OnSwipeEnded(double distance, double speed)
    {
        var isFlung = Math.Abs(speed) > FlingSpeed && Math.Sign(speed) == Math.Sign(distance);
        var isFarEnough = isFlung || Math.Abs(distance) >= Bounds.Width * SwipeShare;
        if (isFarEnough && distance < 0)
        {
            SlideFrontOut();
            return;
        }

        PutFrontBack();
        if (isFarEnough)
            Edit();
    }

    private void OnSwiped(double distance)
    {
        _isSwiped = true;
        PseudoClasses.Set(SwipingLeft, distance < 0);
        PseudoClasses.Set(SwipingRight, distance > 0);
        _front?.SetCurrentValue(TransitionsProperty, null);
        SetFrontOffset(distance);
    }

    private void SlideFrontOut()
    {
        _front?.ClearValue(TransitionsProperty);
        SetFrontOffset(-Bounds.Width);
        DispatcherTimer.RunOnce(Delete, _slideTime);
    }

    private void PutFrontBack()
    {
        _front?.ClearValue(TransitionsProperty);
        SetFrontOffset(0);
        DispatcherTimer.RunOnce(HideBack, _slideTime);
    }

    private void HideBack()
    {
        PseudoClasses.Set(SwipingLeft, false);
        PseudoClasses.Set(SwipingRight, false);
    }

    private void SetFrontOffset(double offset)
    {
        var builder = TransformOperations.CreateBuilder(1);
        builder.AppendTranslate(offset, 0);
        _front?.SetCurrentValue(RenderTransformProperty, builder.Build());
    }

    /// <summary>Moves the focus to the row below, or above when this one is the last, as this row is about to go.</summary>
    private void FocusNeighbor()
    {
        ItemRow[] rows = [.. TopLevel.GetTopLevel(this)?.GetVisualDescendants().OfType<ItemRow>() ?? []];
        var index = Array.IndexOf(rows, this);
        (rows.ElementAtOrDefault(index + 1) ?? rows.ElementAtOrDefault(index - 1))?.Focus(NavigationMethod.Tab);
    }

    private void Delete() => Run(DeleteCommand);

    private void Edit() => Run(EditCommand);

    private void Run(ICommand? command)
    {
        if (command?.CanExecute(CommandParameter) == true)
            command.Execute(CommandParameter);
    }
}
