using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Review;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.ReviewServ;
using Listomato.Data;
using Listomato.Service.NotificationServ;
using Listomato.Service.SheetServ;

namespace Listomato.ViewModels;

/// <summary>Shows how far the achievements of a year have come, and leads to its review.</summary>
public sealed partial class ShoppingYearViewModel : SheetViewModel
{
    public AppTexts Texts { get; }

    public bool HasSeveralYears => Years.Count > 1;
    public bool HasTrips => Review is { TripCount: > 0 };
    public string ItemCountText => YearPresenter.Format(Review?.ItemCount ?? 0);
    public string ReachedText => Review is null ? "" : _presenter.DescribeReached(Review);
    public IReadOnlyList<AchievementRow> Achievements => Review is null ? [] : _presenter.DescribeAchievements(Review);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSeveralYears))]
    public partial IReadOnlyList<int> Years { get; private set; } = [];

    [ObservableProperty]
    public partial int Year { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTrips), nameof(ItemCountText), nameof(ReachedText), nameof(Achievements))]
    [NotifyCanExecuteChangedFor(nameof(WatchCommand))]
    private partial YearReview? Review { get; set; }

    private readonly IReviewService _reviews;
    private readonly IHistoryService _history;
    private readonly INotificationService _notifications;
    private readonly ISheetService _sheets;
    private readonly YearPresenter _presenter;
    private readonly StoryViewModel _story;
    private SheetViewModel? _origin;

    public ShoppingYearViewModel(
        IReviewService reviews,
        IHistoryService history,
        INotificationService notifications,
        ISheetService sheets,
        YearPresenter presenter,
        StoryViewModel story,
        AppTexts texts)
    {
        _reviews = reviews;
        _history = history;
        _notifications = notifications;
        _sheets = sheets;
        _presenter = presenter;
        _story = story;
        Texts = texts;
    }

    /// <summary>Shows this year, and returns to the sheet it was opened from.</summary>
    public void Open(SheetViewModel origin)
    {
        ArgumentNullException.ThrowIfNull(origin);

        _origin = origin;
        Years = _reviews.Years;
        Year = Years[0];
        Review = _reviews.Review(Year);
        IsOnSecondPage = true;
        _sheets.Open(this);
    }

    protected override void GoBack()
    {
        if (_origin is not null)
            _sheets.Open(_origin);
    }

    partial void OnYearChanged(int value) => Review = _reviews.Review(value);

    [RelayCommand(CanExecute = nameof(HasTrips))]
    private void Watch() => _story.Open(Year, origin: this);

    [RelayCommand(CanExecute = nameof(HasTrips))]
    private void ClearHistory()
    {
        var before = _history.Clear();
        _sheets.Close();
        _notifications.Show(Texts.HistoryCleared, Texts.Undo, () => _history.Restore(before));
    }
}
