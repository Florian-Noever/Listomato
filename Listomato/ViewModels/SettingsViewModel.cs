using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Settings;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.SettingsServ;
using Listomato.Data;
using Listomato.Repository.NoticeRepo;
using Listomato.Repository.TextRepo;
using Listomato.Service.ScreenServ;
using Listomato.Service.SheetServ;
using Listomato.Service.UpdateServ;

namespace Listomato.ViewModels;

/// <summary>Lets the user change the settings, which take effect right away.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    public AppTexts Texts { get; }
    public IReadOnlyList<LanguageChoice> Languages => field ??= CreateLanguages();
    public IReadOnlyList<ThemeChoice> Themes { get; }
    public bool CanKeepScreenOn { get; }
    public bool CanUpdate { get; }
    public string VersionText { get; }
    public string Licences => field ??= _notices.Load();

    /// <summary>Whether the licences are shown instead of the settings.</summary>
    [ObservableProperty]
    public partial bool IsShowingLicences { get; private set; }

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

    public bool UpdatesAutomatically
    {
        get => _settings.Current.UpdatesAutomatically;
        set => Update(settings => settings with { UpdatesAutomatically = value });
    }

    private readonly ISettingsService _settings;
    private readonly ICatalogRepository _catalog;
    private readonly ITextRepository _texts;
    private readonly INoticeRepository _notices;
    private readonly ISheetService _sheets;

    public SettingsViewModel(
        ISettingsService settings,
        ICatalogRepository catalog,
        ITextRepository textRepository,
        INoticeRepository notices,
        IScreenService screen,
        IUpdateService updates,
        ISheetService sheets,
        AppTexts texts)
    {
        _settings = settings;
        _catalog = catalog;
        _texts = textRepository;
        _notices = notices;
        _sheets = sheets;
        Texts = texts;
        CanKeepScreenOn = screen.IsSupported;
        CanUpdate = updates.IsSupported;
        VersionText = AppTexts.Fill(texts.Version, AppVersion.Current);
        Themes = [new(AppTheme.System, texts.SystemTheme), new(AppTheme.Light, texts.LightTheme), new(AppTheme.Dark, texts.DarkTheme)];
    }

    public void Open()
    {
        IsShowingLicences = false;
        _sheets.Open(this);
    }

    [RelayCommand]
    private void ShowLicences() => IsShowingLicences = true;

    [RelayCommand]
    private void HideLicences() => IsShowingLicences = false;

    private void Update(Func<AppSettings, AppSettings> change) => _settings.Update(change);

    private LanguageChoice[] CreateLanguages()
        => [new(null, Texts.SystemLanguage), .. _catalog.LanguageCodes.Select(code => new LanguageChoice(code, _texts.Load(code).LanguageName)).OrderBy(language => language.Name, StringComparer.Ordinal)];
}
