using System.Globalization;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

using Listomato.Core.Data.History;
using Listomato.Core.Data.Settings;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Service.ClipboardServ;
using Listomato.Service.PictureServ;
using Listomato.ViewModels;
using Listomato.Views;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Views;

public sealed class YearReviewTests : IDisposable
{
    private const int Year = 2027;

    private static readonly TimeSpan _deliveryTime = TimeSpan.FromSeconds(20);

    private readonly RecordingPictureService _pictures = new();
    private readonly FixedTimeProvider _clock = new(new DateTimeOffset(Year, 12, 14, 12, 0, 0, TimeSpan.Zero));
    private readonly ServiceProvider _services;
    private readonly MainWindow _window;
    private readonly IHistoryService _history;

    public YearReviewTests()
    {
        _services = TestServices.Create(clock: _clock, configure: services => services.AddSingleton<IPictureService>(_pictures).AddSingleton<IClipboardService>(new RecordingClipboardService()));
        App.LoadStoredStateAsync(_services).GetAwaiter().GetResult();
        _history = _services.GetRequiredService<IHistoryService>();
        _history.Restore(new PurchaseHistory
        {
            Trips = [CreateTrip(2026, "bread"), CreateTrip(Year, "milk", "banana"), CreateTrip(Year, "milk"), CreateTrip(Year, "milk", "tomato")],
        });
        _window = new MainWindow { Content = _services.GetRequiredService<MainView>() };
        _window.Show();
        HeadlessInput.Render();
    }

    private AppSettings Settings => _services.GetRequiredService<ISettingsService>().Current;

    public void Dispose()
    {
        _window.Close();
        _services.Dispose();
    }

    [AvaloniaFact]
    public void Settings_ShowTheYearOnlyWhenItIsTurnedOn()
    {
        OpenSettings();
        var before = Find<Button>().Any(button => button.IsEffectivelyVisible && button.Content is "Dein Einkaufsjahr");

        Find<SwitchSettingItem>().Single(item => item.Headline is "Jahresrückblick und Erfolge").IsChecked = true;
        HeadlessInput.Render();

        Assert.False(before);
        Assert.True(Settings.ShowsYearReview);
        Assert.True(FindButton("Dein Einkaufsjahr").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Year_ShowsHowFarTheAchievementsHaveCome()
    {
        OpenYear();

        var achievements = Find<ShoppingYearView>().Single().GetVisualDescendants().OfType<Grid>().Where(grid => grid.Classes.Contains("achievement")).Select(grid => (AchievementRow)grid.DataContext!).ToList();

        Assert.Equal(20, achievements.Count);
        Assert.Equal(("Auf geht’s", true, "3/1"), (achievements[0].Name, achievements[0].IsReached, achievements[0].CountText));
        Assert.Equal(("Warmgelaufen", false, "5/100"), (achievements[1].Name, achievements[1].IsReached, achievements[1].CountText));
        Assert.Contains("1/20", GetTexts());
        Assert.Contains("5", GetTexts());
    }

    [AvaloniaFact]
    public void Year_AnotherOneChosen_ShowsThatOne()
    {
        OpenYear();
        var years = Find<ShoppingYearView>().Single().GetVisualDescendants().OfType<ComboBox>().Single();

        years.SelectedItem = 2026;
        HeadlessInput.Render();

        Assert.Equal([2027, 2026], years.Items);
        Assert.Contains("1", GetTexts());
    }

    [AvaloniaFact]
    public void Year_WithoutPurchases_ExplainsHowItFills()
    {
        _history.Clear();

        OpenYear();

        Assert.Contains("Hak beim Einkaufen etwas ab, dann füllt sich dein Jahr.", GetTexts());
        Assert.DoesNotContain(Find<Button>(), button => button.IsEffectivelyVisible && button.Content is "Rückblick ansehen");
        Assert.False(FindButton("Verlauf löschen").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Year_HistoryCleared_CanBeBroughtBack()
    {
        OpenYear();

        HeadlessInput.Invoke(FindButton("Verlauf löschen"));
        var cleared = _history.Current.Trips.Count;
        HeadlessInput.Invoke(Find<Snackbar>().Single().GetVisualDescendants().OfType<Button>().Single());

        Assert.Equal((0, 4), (cleared, _history.Current.Trips.Count));
    }

    [AvaloniaFact]
    public async Task Story_IsWalkedThroughWithClicksSwipesAndKeys()
    {
        await OpenStoryAsync();
        List<string?> cards = [GetCard()];

        await GoAsync(() => HeadlessInput.Click(FindZone("Weiter")));
        cards.Add(GetCard());
        await HeadlessInput.SwipeAsync(Find<StoryView>().Single(), new Vector(-150, 0));
        cards.Add(GetCard());
        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.ArrowRight));
        cards.Add(GetCard());
        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.ArrowRight));
        cards.Add(GetCard());
        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.ArrowRight));
        cards.Add(GetCard());
        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.ArrowLeft));
        cards.Add(GetCard());
        await HeadlessInput.SwipeAsync(Find<StoryView>().Single(), new Vector(150, 0));
        cards.Add(GetCard());
        await GoAsync(() => HeadlessInput.Click(FindZone("Zurück")));
        cards.Add(GetCard());

        Assert.Equal(
            [nameof(OpeningCard), nameof(NumbersCard), nameof(FavoritesCard), nameof(AchievementsCard), nameof(SummaryCard), nameof(SummaryCard), nameof(AchievementsCard), nameof(FavoritesCard), nameof(NumbersCard)],
            cards);
    }

    [AvaloniaFact]
    public async Task Story_TellsAboutTheYear()
    {
        await OpenStoryAsync();
        var opening = GetTexts();
        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.ArrowRight));
        var numbers = GetTexts();
        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.ArrowRight));
        var favorites = GetTexts();

        AssertShows(["Dein Einkaufsjahr", "2027"], opening);
        AssertShows(["5", "Artikel abgehakt", "Einkäufe", "3", "Artikel pro Einkauf", "2", "Liebster Tag", "Samstag", new TimeOnly(10, 0).ToString("t", CultureInfo.CurrentCulture), "Obst & Gemüse"], numbers);
        AssertShows(["Milch", "3×", "Bananen", "1×"], favorites);
    }

    [AvaloniaFact]
    public async Task Story_Closed_ReturnsToTheYear()
    {
        await OpenStoryAsync();

        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.Escape));

        Assert.Empty(Find<StoryView>());
        Assert.True(Find<ShoppingYearView>().Single().IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task Story_BackButtonOfTheSystem_ClosesOnlyTheStory()
    {
        await OpenStoryAsync();

        var request = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        await GoAsync(() => _window.RaiseEvent(request));

        Assert.True(request.Handled);
        Assert.Empty(Find<StoryView>());
        Assert.True(_services.GetRequiredService<MainViewModel>().Sheets.IsOpen);
    }

    [AvaloniaFact]
    public async Task Story_LastCard_IsSharedAsAPicture()
    {
        await OpenLastCardAsync();

        HeadlessInput.Click(FindButton("Bild teilen"));
        await _pictures.Delivery.WaitAsync(_deliveryTime);

        var (name, png) = Assert.Single(_pictures.Pictures);
        using var picture = new Bitmap(new MemoryStream(png));
        Assert.Equal("listomato-2027.png", name);
        Assert.True(picture.PixelSize is { Width: 1092, Height: > 1000 }, $"The picture is {picture.PixelSize}.");
    }

    [AvaloniaFact]
    public async Task Story_SharedAgainWhileTheMenuIsOpen_HandsOverOnePictureAndStillListensToTheKeyboard()
    {
        var menu = new TaskCompletionSource();
        _pictures.Menu = menu.Task;
        await OpenLastCardAsync();

        HeadlessInput.Click(FindButton("Bild teilen"));
        await _pictures.Delivery.WaitAsync(_deliveryTime);
        await GoAsync(() => HeadlessInput.Click(FindButton("Bild teilen")));
        menu.SetResult();
        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.Escape));

        Assert.Single(_pictures.Pictures);
        Assert.Empty(Find<StoryView>());
    }

    [AvaloniaTheory]
    [InlineData(true, 14, 0)]
    [InlineData(true, 15, 1)]
    [InlineData(false, 15, 0)]
    public void TryAnnounce_PointsOutTheReviewOnceWhenItIsTurnedOnAndTheYearIsOver(bool isOn, int day, int expected)
    {
        _services.GetRequiredService<ISettingsService>().Update(settings => settings with { ShowsYearReview = isOn });
        _clock.Now = new DateTimeOffset(Year, 12, day, 12, 0, 0, TimeSpan.Zero);
        var story = _services.GetRequiredService<StoryViewModel>();

        var isAnnounced = story.TryAnnounce();
        HeadlessInput.Render();
        var messages = Find<Snackbar>().Count(bar => bar.Message is "Dein Rückblick auf 2027 ist da.");

        Assert.Equal((expected, expected == 0 ? null : (int?)Year), (messages, Settings.AnnouncedReview));
        Assert.Equal(expected == 1, isAnnounced);
        Assert.False(story.TryAnnounce());
    }

    [AvaloniaFact]
    public void TryAnnounce_BehindAnOpenSheet_WaitsUntilTheNextTime()
    {
        _services.GetRequiredService<ISettingsService>().Update(settings => settings with { ShowsYearReview = true });
        _clock.Now = new DateTimeOffset(Year, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var story = _services.GetRequiredService<StoryViewModel>();
        OpenSettings();
        var behindTheSheet = story.TryAnnounce();

        _services.GetRequiredService<MainViewModel>().Sheets.Close();

        Assert.False(behindTheSheet);
        Assert.True(story.TryAnnounce());
    }

    [AvaloniaFact]
    public async Task TryAnnounce_Watched_OpensTheStoryAndReturnsToTheList()
    {
        _services.GetRequiredService<ISettingsService>().Update(settings => settings with { ShowsYearReview = true });
        _clock.Now = new DateTimeOffset(Year + 1, 1, 5, 12, 0, 0, TimeSpan.Zero);
        _services.GetRequiredService<StoryViewModel>().TryAnnounce();
        HeadlessInput.Render();

        await GoAsync(() => HeadlessInput.Invoke(Find<Snackbar>().Single().GetVisualDescendants().OfType<Button>().Single()));
        var isShown = Find<StoryView>().Any();
        await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.Escape));

        Assert.True(isShown);
        Assert.Empty(Find<StoryView>());
        Assert.False(_services.GetRequiredService<MainViewModel>().Sheets.IsOpen);
    }

    [AvaloniaFact]
    public async Task Sharing_AList_IsRemembered()
    {
        _services.GetRequiredService<IShoppingListService>().Add("Milch");
        var sharing = _services.GetRequiredService<SharingViewModel>();
        sharing.Open();

        await sharing.CopyCommand.ExecuteAsync(null);

        Assert.Equal([new DateOnly(Year, 12, 14)], _history.Current.SharingDays);
    }

    private async Task OpenLastCardAsync()
    {
        await OpenStoryAsync();
        for (var card = 1; card < 5; card++)
            await GoAsync(() => HeadlessInput.Press(_window, PhysicalKey.ArrowRight));
    }

    private static void AssertShows(string[] expected, IEnumerable<string> texts) => Assert.Empty(expected.Except(texts));

    private static ShoppingTrip CreateTrip(int year, params string[] articles)
    {
        var start = new DateTimeOffset(year, 5, 1, 10, 0, 0, TimeSpan.Zero);
        return new ShoppingTrip { Start = start, End = start, Articles = articles };
    }

    private void OpenSettings()
    {
        _services.GetRequiredService<HeaderViewModel>().OpenSettingsCommand.Execute(null);
        HeadlessInput.Render();
    }

    private void OpenYear()
    {
        _services.GetRequiredService<ISettingsService>().Update(settings => settings with { ShowsYearReview = true });
        OpenSettings();
        HeadlessInput.Invoke(FindButton("Dein Einkaufsjahr"));
    }

    private Task OpenStoryAsync()
    {
        OpenYear();
        return GoAsync(() => HeadlessInput.Invoke(FindButton("Rückblick ansehen")));
    }

    /// <summary>Does something and waits until the cards stand still.</summary>
    private static async Task GoAsync(Action act)
    {
        act();
        await HeadlessInput.SettleAsync();
        await HeadlessInput.SettleAsync();
    }

    private string? GetCard() => Find<StoryView>().Single().DataContext is StoryViewModel story ? story.Card?.GetType().Name : null;

    private List<string> GetTexts() => [.. Find<TextBlock>().Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text)).Select(text => text.Text!)];

    private Button FindZone(string name) => Find<Button>().Single(button => button.Classes.Contains("story-zone") && AutomationProperties.GetName(button) == name);

    private Button FindButton(string text) => Find<Button>().First(button => button.IsEffectivelyVisible && button.Content as string == text);

    private IEnumerable<T> Find<T>() where T : Visual => _window.GetVisualDescendants().OfType<T>();
}
