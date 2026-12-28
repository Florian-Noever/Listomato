using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;

using Listomato.ViewModels;

namespace Listomato.Views;

public sealed partial class IconPickerView : UserControl
{
    public static readonly StyledProperty<ICommand?> BackCommandProperty = AvaloniaProperty.Register<IconPickerView, ICommand?>(nameof(BackCommand));
    public static readonly StyledProperty<IReadOnlyList<IconChoice>> ChoicesProperty = AvaloniaProperty.Register<IconPickerView, IReadOnlyList<IconChoice>>(nameof(Choices), []);
    public static readonly StyledProperty<IReadOnlyList<IconRow>> RowsProperty = AvaloniaProperty.Register<IconPickerView, IReadOnlyList<IconRow>>(nameof(Rows), []);
    public static readonly StyledProperty<double> SymbolSizeProperty = AvaloniaProperty.Register<IconPickerView, double>(nameof(SymbolSize), 52);

    public IconPickerView()
    {
        InitializeComponent();
        Scroller.SizeChanged += (_, _) => ArrangeRows();
    }

    /// <summary>Leaves the choice without a change.</summary>
    public ICommand? BackCommand
    {
        get => GetValue(BackCommandProperty);
        set => SetValue(BackCommandProperty, value);
    }

    public IReadOnlyList<IconChoice> Choices
    {
        get => GetValue(ChoicesProperty);
        set => SetValue(ChoicesProperty, value);
    }

    /// <summary>The choices in rows that fit the width of the view.</summary>
    public IReadOnlyList<IconRow> Rows
    {
        get => GetValue(RowsProperty);
        private set => SetValue(RowsProperty, value);
    }

    /// <summary>The width and height of a symbol to choose.</summary>
    public double SymbolSize
    {
        get => GetValue(SymbolSizeProperty);
        set => SetValue(SymbolSizeProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChoicesProperty || change.Property == SymbolSizeProperty)
            ArrangeRows();
    }

    private void ArrangeRows()
    {
        if (Scroller.Bounds.Width > 0)
            Rows = [.. Choices.Chunk(Math.Max(1, (int)(Scroller.Bounds.Width / SymbolSize))).Select(choices => new IconRow(choices))];
    }
}
