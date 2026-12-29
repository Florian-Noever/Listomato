using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Service.DensityServ;
using Listomato.Service.FontServ;
using Listomato.Service.ScreenServ;
using Listomato.Service.ThemeServ;
using Listomato.ViewModels;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Views;

/// <summary>Shows the app as soon as what it has stored is loaded, applies the settings to it, and shows it anew in another language.</summary>
public sealed partial class AppView : UserControl
{
    private IServiceProvider? _services;
    private ISettingsService? _settings;
    private IFontService? _fonts;
    private string? _language;
    private bool _hasLookedForUpdate;

    public AppView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        App.Restarted += Show;
        App.TextReceived += OpenReceivedText;
        Show();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        App.Restarted -= Show;
        App.TextReceived -= OpenReceivedText;
        _settings?.Changed -= ApplySettings;
        _settings = null;
        _fonts?.Changed -= RefreshTexts;
        _fonts = null;
        _services = null;
        Content = null;
    }

    private async void Show()
    {
        await App.LoadStoredStateAsync();
        var language = App.Services.GetRequiredService<ILanguageService>().Language;
        await App.Services.GetRequiredService<IFontService>().PrepareAsync(language.Code);
        if (VisualRoot is null)
            return;

        _settings?.Changed -= ApplySettings;
        _fonts?.Changed -= RefreshTexts;
        _services = App.Services;
        _fonts = _services.GetRequiredService<IFontService>();
        _fonts.Changed += RefreshTexts;
        _settings = _services.GetRequiredService<ISettingsService>();
        _settings.Changed += ApplySettings;
        _language = _settings.Current.Language;
        FlowDirection = language.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        ApplySettings();

        Content = _services.GetRequiredService<MainView>();
        OpenReceivedText();
        // One message would replace the other, and a new version is still there at the next start.
        if (!_services.GetRequiredService<StoryViewModel>().TryAnnounce())
            await LookForUpdateAsync(_services);
    }

    private async void ApplySettings()
    {
        if (_services is null || _settings?.Current is not { } settings)
            return;

        _services.GetRequiredService<IThemeService>().Apply(settings.Theme);
        _services.GetRequiredService<IDensityService>().Apply(settings.Density);
        _services.GetRequiredService<IScreenService>().KeepOn(settings.KeepsScreenOn);
        if (settings.Language == _language)
            return;

        _language = settings.Language;
        await App.RestartAsync();
    }

    /// <summary>Looks for a newer version once, and not again when the app is shown in another language.</summary>
    private Task LookForUpdateAsync(IServiceProvider services)
    {
        if (_hasLookedForUpdate || services.GetService<UpdateViewModel>() is not { } updates)
            return Task.CompletedTask;

        _hasLookedForUpdate = true;
        return updates.CheckAtStartAsync();
    }

    /// <summary>Has all texts laid out anew, which they do when a property they inherit changes, even to something that looks the same.</summary>
    private void RefreshTexts() => TextElement.SetFontVariations(this, TextElement.GetFontVariations(this) is null ? FontVariationSettings.Empty : null);

    private void OpenReceivedText()
    {
        if (_services is not null && App.TakeReceivedText() is { } text)
            _services.GetRequiredService<MainViewModel>().Receive(text);
    }
}
