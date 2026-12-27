using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Threading;

using Listomato.Service.NotificationServ;
using Listomato.Service.TopLevelServ;
using Listomato.ViewModels;

namespace Listomato.Views;

public sealed partial class MainView : UserControl
{
    public static readonly StyledProperty<Thickness> TopMarginProperty = AvaloniaProperty.Register<MainView, Thickness>(nameof(TopMargin));
    public static readonly StyledProperty<Thickness> BottomMarginProperty = AvaloniaProperty.Register<MainView, Thickness>(nameof(BottomMargin));
    public static readonly StyledProperty<Thickness> KeyboardMarginProperty = AvaloniaProperty.Register<MainView, Thickness>(nameof(KeyboardMargin));

    private readonly MainViewModel _viewModel;
    private readonly ITopLevelProvider _topLevelProvider;
    private TopLevel? _root;
    private IInsetsManager? _systemBars;
    private IInputPane? _keyboard;

    public MainView(MainViewModel viewModel, INotificationService notifications, ITopLevelProvider topLevelProvider)
    {
        InitializeComponent();
        _topLevelProvider = topLevelProvider;
        DataContext = _viewModel = viewModel;
        notifications.Setup(Snackbars);
    }

    /// <summary>The room the system takes at the top and at the sides, for its status bar and the camera.</summary>
    public Thickness TopMargin
    {
        get => GetValue(TopMarginProperty);
        private set => SetValue(TopMarginProperty, value);
    }

    /// <summary>The room the system takes at the bottom, for its navigation bar. The background still reaches down to the edge.</summary>
    public Thickness BottomMargin
    {
        get => GetValue(BottomMarginProperty);
        private set => SetValue(BottomMarginProperty, value);
    }

    /// <summary>The room the on-screen keyboard takes.</summary>
    public Thickness KeyboardMargin
    {
        get => GetValue(KeyboardMarginProperty);
        private set => SetValue(KeyboardMarginProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _root = TopLevel.GetTopLevel(this);
        if (_root is not null)
            _topLevelProvider.SetTopLevel(_root);
        _systemBars = _root?.InsetsManager;
        _keyboard = _root?.InputPane;

        // Android measures its bars before it knows the scaling of the screen, and does not report them again afterwards.
        _root?.ScalingChanged += OnScalingChanged;
        _systemBars?.SafeAreaChanged += OnSafeAreaChanged;
        _keyboard?.StateChanged += OnKeyboardStateChanged;
        _viewModel.Entry.Added += OnAdded;
        KeepClearOfSystem();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        _root?.ScalingChanged -= OnScalingChanged;
        _systemBars?.SafeAreaChanged -= OnSafeAreaChanged;
        _keyboard?.StateChanged -= OnKeyboardStateChanged;
        _viewModel.Entry.Added -= OnAdded;
        _root = null;
        _systemBars = null;
        _keyboard = null;
    }

    private void OnScalingChanged(object? sender, EventArgs e) => KeepClearOfSystem();

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) => KeepClearOfSystem();

    private void OnKeyboardStateChanged(object? sender, InputPaneStateEventArgs e) => KeepClearOfSystem();

    private void OnAdded(Guid itemId) => Dispatcher.UIThread.Post(() => Items.ScrollTo(itemId), DispatcherPriority.Background);

    private void KeepClearOfSystem()
    {
        var safeArea = _systemBars?.SafeAreaPadding ?? default;
        var keyboard = GetHeightCoveredByKeyboard();
        TopMargin = new Thickness(safeArea.Left, safeArea.Top, safeArea.Right, 0);
        BottomMargin = new Thickness(0, 0, 0, Math.Max(0, safeArea.Bottom - keyboard));
        KeyboardMargin = new Thickness(0, 0, 0, keyboard);
    }

    private double GetHeightCoveredByKeyboard()
    {
        if (_root is null || _keyboard is not { State: InputPaneState.Open } keyboard)
            return 0;

        var bottom = this.TranslatePoint(new Point(0, Bounds.Height), _root)?.Y ?? Bounds.Height;
        return Math.Max(0, bottom - keyboard.OccludedRect.Top);
    }
}
