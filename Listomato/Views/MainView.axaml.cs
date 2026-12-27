using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;

using Listomato.ViewModels;

namespace Listomato.Views;

public sealed partial class MainView : UserControl
{
    private readonly Thickness _inputBarMargin;
    private IInsetsManager? _systemBars;
    private IInputPane? _keyboard;

    public MainView(MainViewModel viewModel)
    {
        InitializeComponent();
        _inputBarMargin = InputBar.Margin;
        DataContext = viewModel;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        var root = TopLevel.GetTopLevel(this);
        _systemBars = root?.InsetsManager;
        _keyboard = root?.InputPane;

        if (_systemBars is not null)
            _systemBars.SafeAreaChanged += OnSafeAreaChanged;
        if (_keyboard is not null)
            _keyboard.StateChanged += OnKeyboardStateChanged;
        KeepClearOfSystem();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        if (_systemBars is not null)
            _systemBars.SafeAreaChanged -= OnSafeAreaChanged;
        if (_keyboard is not null)
            _keyboard.StateChanged -= OnKeyboardStateChanged;
        _systemBars = null;
        _keyboard = null;
    }

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) => KeepClearOfSystem();

    private void OnKeyboardStateChanged(object? sender, InputPaneStateEventArgs e) => KeepClearOfSystem();

    /// <summary>
    /// Keeps the content clear of the system bars and of the on-screen keyboard, which both can cover the view.
    /// The background of the input bar still reaches down to the edge of the screen.
    /// </summary>
    private void KeepClearOfSystem()
    {
        var safeArea = _systemBars?.SafeAreaPadding ?? default;
        var keyboard = GetHeightCoveredByKeyboard();
        Page.Margin = new Thickness(safeArea.Left, safeArea.Top, safeArea.Right, keyboard);
        InputBar.Margin = _inputBarMargin + new Thickness(0, 0, 0, Math.Max(0, safeArea.Bottom - keyboard));
    }

    private double GetHeightCoveredByKeyboard()
    {
        if (_keyboard is not { State: InputPaneState.Open } keyboard || TopLevel.GetTopLevel(this) is not { } root)
            return 0;

        var bottom = this.TranslatePoint(new Point(0, Bounds.Height), root)?.Y ?? Bounds.Height;
        return Math.Max(0, bottom - keyboard.OccludedRect.Top);
    }
}
