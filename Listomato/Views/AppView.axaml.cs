using Avalonia;
using Avalonia.Controls;

using Listomato.Core.Service.SettingsServ;
using Listomato.Data;
using Listomato.Service.NotificationServ;
using Listomato.Service.ScreenServ;
using Listomato.Service.ThemeServ;
using Listomato.Service.UpdateServ;
using Listomato.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Listomato.Views;

/// <summary>Shows the app as soon as what it has stored is loaded, applies the settings to it, and shows it anew in another language.</summary>
public sealed partial class AppView : UserControl
{
    private IServiceProvider? _services;
    private ISettingsService? _settings;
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
        _services = null;
        Content = null;
    }

    private async void Show()
    {
        await App.LoadStoredStateAsync();
        if (VisualRoot is null)
            return;

        _settings?.Changed -= ApplySettings;
        _services = App.Services;
        _settings = _services.GetRequiredService<ISettingsService>();
        _settings.Changed += ApplySettings;
        _language = _settings.Current.Language;
        ApplySettings();

        Content = _services.GetRequiredService<MainView>();
        OpenReceivedText();
        await UpdateAsync(_services);
    }

    private async void ApplySettings()
    {
        if (_services is null || _settings?.Current is not { } settings)
            return;

        _services.GetRequiredService<IThemeService>().Apply(settings.Theme);
        _services.GetRequiredService<IScreenService>().KeepOn(settings.KeepsScreenOn);
        if (settings.Language == _language)
            return;

        _language = settings.Language;
        await App.RestartAsync();
    }

    /// <summary>Loads a newer version in the background. Without a network the next start tries again.</summary>
    private async Task UpdateAsync(IServiceProvider services)
    {
        var updates = services.GetRequiredService<IUpdateService>();
        if (_hasLookedForUpdate || !updates.IsSupported || !services.GetRequiredService<ISettingsService>().Current.UpdatesAutomatically)
            return;

        _hasLookedForUpdate = true;
        try
        {
            if (await updates.PrepareAsync() is { } version)
                ShowUpdate(services, version);
        }
        catch (HttpRequestException ex)
        {
            services.GetRequiredService<ILogger<AppView>>().LogWarning(ex, "The releases cannot be reached");
        }
    }

    private static void ShowUpdate(IServiceProvider services, string version)
    {
        var texts = services.GetRequiredService<AppTexts>();
        services.GetRequiredService<INotificationService>().Show(AppTexts.Fill(texts.UpdateReady, version), texts.Restart, services.GetRequiredService<IUpdateService>().Restart);
    }

    private void OpenReceivedText()
    {
        if (_services is not null && App.TakeReceivedText() is { } text)
            _services.GetRequiredService<MainViewModel>().Receive(text);
    }
}
