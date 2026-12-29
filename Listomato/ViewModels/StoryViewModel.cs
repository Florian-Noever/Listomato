using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Service.ReviewServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Data;
using Listomato.Service.NotificationServ;
using Listomato.Service.PictureServ;
using Listomato.Service.SheetServ;

namespace Listomato.ViewModels;

/// <summary>Tells about a year on cards that follow each other. The last one can be shared as a picture.</summary>
public sealed partial class StoryViewModel : ObservableObject
{
    public AppTexts Texts { get; }

    /// <summary>What the button below the picture says.</summary>
    public string ShareText => _pictures.CanSend ? Texts.SharePicture : Texts.Save;

    /// <summary>The story while it is told; null when it is closed.</summary>
    public StoryViewModel? Opened => Cards.Count > 0 ? this : null;

    public StoryCard? Card => Cards.ElementAtOrDefault(Position);

    /// <summary>For each card, whether it was shown already.</summary>
    public IReadOnlyList<bool> Progress => [.. Cards.Select((_, index) => index <= Position)];

    public bool IsLast => Position == Cards.Count - 1;

    /// <summary>Whether the card came from the start of the story, not from its end.</summary>
    [ObservableProperty]
    public partial bool IsGoingBack { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Opened))]
    private partial IReadOnlyList<StoryCard> Cards { get; set; } = [];

    [ObservableProperty]
    private partial int Position { get; set; }

    private readonly IReviewService _reviews;
    private readonly ISettingsService _settings;
    private readonly IPictureService _pictures;
    private readonly INotificationService _notifications;
    private readonly ISheetService _sheets;
    private readonly YearPresenter _presenter;
    private SheetViewModel? _origin;
    private int _year;

    public StoryViewModel(
        IReviewService reviews,
        ISettingsService settings,
        IPictureService pictures,
        INotificationService notifications,
        ISheetService sheets,
        YearPresenter presenter,
        AppTexts texts)
    {
        _reviews = reviews;
        _settings = settings;
        _pictures = pictures;
        _notifications = notifications;
        _sheets = sheets;
        _presenter = presenter;
        Texts = texts;
    }

    private bool CanGoBack => Position > 0;

    private bool CanGoOn => !IsLast;

    /// <summary>Tells about a year, and returns to the sheet it was opened from.</summary>
    public void Open(int year, SheetViewModel? origin = null)
    {
        _year = year;
        _origin = origin;
        _sheets.Close();
        Cards = _presenter.CreateCards(_reviews.Review(year));
        Show(0);
    }

    /// <summary>Points out the review of a year once, when that is about to end or has just ended.</summary>
    /// <returns>Whether it did so now.</returns>
    public bool TryAnnounce()
    {
        if (!_settings.Current.ShowsYearReview || _sheets.IsOpen || _reviews.FinishedYear is not { } year || _settings.Current.AnnouncedReview >= year)
            return false;

        _settings.Update(settings => settings with { AnnouncedReview = year });
        _notifications.Show(AppTexts.Fill(Texts.ReviewReady, year), Texts.Watch, () => Open(year));
        return true;
    }

    public Task ShareAsync(byte[] picture) => _pictures.DeliverAsync($"listomato-{YearPresenter.Format(_year)}.png", picture);

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void GoBack() => Show(Position - 1);

    [RelayCommand(CanExecute = nameof(CanGoOn))]
    private void GoOn() => Show(Position + 1);

    [RelayCommand]
    private void Close()
    {
        Cards = [];
        if (_origin is not null)
            _sheets.Open(_origin);
    }

    private void Show(int position)
    {
        IsGoingBack = position < Position;
        Position = position;
        OnPropertyChanged(nameof(Card));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(IsLast));
        GoBackCommand.NotifyCanExecuteChanged();
        GoOnCommand.NotifyCanExecuteChanged();
    }
}
