using Avalonia;
using Avalonia.Controls;

namespace Listomato.Controls;

/// <summary>
/// Keeps its child clear of what the window draws into the ends of its title bar, such as the buttons that close and maximize it. A child
/// with a maximum width stays in the middle of the window, as long as it does not reach that far.
/// </summary>
public sealed class TitleBarDecorator : Decorator
{
    public static readonly StyledProperty<double> ReservedLeftProperty = AvaloniaProperty.Register<TitleBarDecorator, double>(nameof(ReservedLeft));
    public static readonly StyledProperty<double> ReservedRightProperty = AvaloniaProperty.Register<TitleBarDecorator, double>(nameof(ReservedRight));

    static TitleBarDecorator() => AffectsMeasure<TitleBarDecorator>(ReservedLeftProperty, ReservedRightProperty);

    /// <summary>The width the window needs at the left end.</summary>
    public double ReservedLeft
    {
        get => GetValue(ReservedLeftProperty);
        set => SetValue(ReservedLeftProperty, value);
    }

    /// <summary>The width the window needs at the right end.</summary>
    public double ReservedRight
    {
        get => GetValue(ReservedRightProperty);
        set => SetValue(ReservedRightProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is not { } child)
            return default;

        child.Measure(GetSlot(child, availableSize).Size);
        return child.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is { } child)
            child.Arrange(GetSlot(child, finalSize));
        return finalSize;
    }

    private Rect GetSlot(Control child, Size size)
    {
        var width = Math.Min(size.Width, child.MaxWidth + child.Margin.Left + child.Margin.Right);
        var left = Math.Max((size.Width - width) / 2, ReservedLeft);
        var right = Math.Min((size.Width + width) / 2, size.Width - ReservedRight);
        return new Rect(left, 0, Math.Max(0, right - left), size.Height);
    }
}
