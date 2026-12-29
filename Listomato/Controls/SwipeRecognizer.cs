using Avalonia;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;

namespace Listomato.Controls;

/// <summary>Follows a pointer that moves sideways, and leaves every other movement to the list, which scrolls.</summary>
internal sealed class SwipeRecognizer : GestureRecognizer
{
    private const double StartDistance = 12;
    private const double MaxSlope = 0.5;
    private const double SpeedSmoothing = 0.5;
    private const ulong RestMilliseconds = 100;

    /// <summary>Raised with the distance from the start of the swipe, which is negative to the left, or to the right where the layout is mirrored.</summary>
    public event Action<double>? Moved;

    /// <summary>Raised when the pointer is lifted, with the distance and the speed in pixels per second.</summary>
    public event Action<double, double>? Ended;

    /// <summary>Raised when something else takes over the pointer.</summary>
    public event Action? Canceled;

    private IPointer? _pointer;
    private bool _isSwiping;
    private Point _start;
    private double _distance;
    private double _speed;
    private ulong _lastMove;

    protected override void PointerPressed(PointerPressedEventArgs e)
    {
        if (_pointer is not null || !e.GetCurrentPoint(null).Properties.IsLeftButtonPressed)
            return;

        _pointer = e.Pointer;
        _start = GetPosition(e);
        _lastMove = e.Timestamp;
        _distance = _speed = 0;
    }

    protected override void PointerMoved(PointerEventArgs e)
    {
        if (e.Pointer != _pointer)
            return;

        var movement = GetPosition(e) - _start;
        if (!_isSwiping && !TryStart(movement))
            return;

        Follow(GetPosition(e).X - _start.X, e.Timestamp);
        e.Handled = true;
    }

    protected override void PointerReleased(PointerReleasedEventArgs e)
    {
        if (e.Pointer != _pointer)
            return;

        var hasSwiped = _isSwiping;
        Reset();
        if (!hasSwiped)
            return;

        e.Handled = true;
        Ended?.Invoke(_distance, e.Timestamp - _lastMove > RestMilliseconds ? 0 : _speed);
    }

    protected override void PointerCaptureLost(IPointer pointer)
    {
        if (pointer != _pointer)
            return;

        var hasSwiped = _isSwiping;
        Reset();
        if (hasSwiped)
            Canceled?.Invoke();
    }

    private Point GetPosition(PointerEventArgs e) => e.GetPosition(Target as Visual);

    private bool TryStart(Vector movement)
    {
        if (Math.Abs(movement.Y) > StartDistance)
            Reset();
        if (_pointer is null || Math.Abs(movement.X) < StartDistance || Math.Abs(movement.Y) > Math.Abs(movement.X) * MaxSlope)
            return false;

        _isSwiping = true;
        _start += new Vector(Math.CopySign(StartDistance, movement.X), 0);
        Capture(_pointer);
        return true;
    }

    private void Follow(double distance, ulong timestamp)
    {
        if (timestamp > _lastMove)
            _speed = _speed * SpeedSmoothing + (distance - _distance) / TimeSpan.FromMilliseconds(timestamp - _lastMove).TotalSeconds * (1 - SpeedSmoothing);

        _distance = distance;
        _lastMove = timestamp;
        Moved?.Invoke(distance);
    }

    private void Reset()
    {
        _pointer = null;
        _isSwiping = false;
    }
}
