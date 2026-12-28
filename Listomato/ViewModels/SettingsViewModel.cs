using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Settings;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.SettingsServ;
using Listomato.Data;
using Listomato.Repository.NoticeRepo;
using Listomato.Repository.TextRepo;
using Listomato.Service.BrowserServ;
using Listomato.Service.ScreenServ;
using Listomato.Service.SheetServ;

namespace Listomato.ViewModels;

/// <summary>Lets the user change the settings, which take effect right away; the second page shows the licences.</summary>
public sealed partial class SettingsViewModel : SheetViewModel
{
    public AppTexts Texts { get; }
    public IReadOnlyList<LanguageChoice> Languages => field ??= CreateLanguages();
    public IReadOnlyList<ThemeChoice> Themes { get; }
    public IReadOnlyList<DensityChoice> Densities { get; }
    public bool CanKeepScreenOn { get; }

    /// <summary>Only released desktop apps update themselves; null for all others.</summary>
    public UpdateViewModel? Updates { get; }

    public string VersionText { get; }
    public string Licences => field ??= _notices.Load();

    public LanguageChoice Language
    {
        get => Languages.First(language => language.Code == _settings.Current.Language);
        set => Update(settings => settings with { Language = value.Code });
    }

    public ThemeChoice Theme
    {
        get => Themes.First(theme => theme.Value == _settings.Current.Theme);
        set => Update(settings => settings with { Theme = value.Value });
    }

    public DensityChoice Density
    {
        get => Densities.First(density => density.Value == _settings.Current.Density);
        set => Update(settings => settings with { Density = value.Value });
    }

    public bool CorrectsMistakes
    {
        get => _settings.Current.CorrectsMistakes;
        set => Update(settings => settings with { CorrectsMistakes = value });
    }

    public bool KeepsScreenOn
    {
        get => _settings.Current.KeepsScreenOn;
        set => Update(settings => settings with { KeepsScreenOn = value });
    }

    private readonly ISettingsService _settings;
    private readonly ICatalogRepository _catalog;
    private readonly ITextRepository _texts;
    private readonly INoticeRepository _notices;
    private readonly IBrowserService _browser;
    private readonly ISheetService _sheets;

    public SettingsViewModel(
        ISettingsService settings,
        ICatalogRepository catalog,
        ITextRepository textRepository,
        INoticeRepository notices,
        IScreenService screen,
        IBrowserService browser,
        ISheetService sheets,
        AppTexts texts,
        UpdateViewModel? updates = null)
    {
        _settings = settings;
        _catalog = catalog;
        _texts = textRepository;
        _notices = notices;
        _browser = browser;
        _sheets = sheets;
        Texts = texts;
        CanKeepScreenOn = screen.IsSupported;
        Updates = updates;
        VersionText = AppTexts.Fill(texts.Version, AppVersion.Current);
        Themes = [new(AppTheme.System, texts.SystemTheme), new(AppTheme.Light, texts.LightTheme), new(AppTheme.Dark, texts.DarkTheme)];
        Densities = [new(UiDensity.Compact, texts.CompactDensity), new(UiDensity.Roomy, texts.RoomyDensity)];
    }

    public void Open()
    {
        IsOnSecondPage = false;
        _sheets.Open(this);
    }

    [RelayCommand]
    private void ShowLicences() => IsOnSecondPage = true;

    [RelayCommand]
    private Task OpenPageAsync(Uri page) => _browser.OpenAsync(page);

    private void Update(Func<AppSettings, AppSettings> change) => _settings.Update(change);

    private LanguageChoice[] CreateLanguages()
        => [new(null, Texts.SystemLanguage), .. _catalog.LanguageCodes.Select(code => new LanguageChoice(code, _texts.Load(code).LanguageName)).OrderBy(language => language.Name, StringComparer.Ordinal)];
}
