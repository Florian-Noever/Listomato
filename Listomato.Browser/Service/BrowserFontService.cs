using System.Runtime.InteropServices.JavaScript;

using Listomato.Browser.Interop;
using Listomato.Service.FontServ;

using Microsoft.Extensions.Logging;

namespace Listomato.Browser.Service;

/// <summary>Loads the fonts for other scripts from the server, that of the chosen language at the start and others when a text needs them.</summary>
internal sealed class BrowserFontService : IFontService
{
    public event Action? Changed;

    private readonly WebFontCollection _fonts;
    private readonly ILogger<BrowserFontService> _logger;
    private readonly HashSet<string> _requested = [];
    private string _language = "";

    public BrowserFontService(WebFontCollection fonts, ILogger<BrowserFontService> logger)
    {
        _fonts = fonts;
        _logger = logger;
        _fonts.CharacterMissing += LoadForCharacter;
    }

    public Task PrepareAsync(string languageCode)
    {
        ArgumentNullException.ThrowIfNull(languageCode);

        _language = languageCode;
        return WebFonts.FindForLanguage(languageCode) is { } file ? LoadAsync(file) : Task.CompletedTask;
    }

    private async void LoadForCharacter(int codepoint)
    {
        if (WebFonts.FindForCharacter(codepoint, _language) is { } file)
            await LoadAsync(file);
    }

    private async Task LoadAsync(string file)
    {
        if (!_requested.Add(file))
            return;

        try
        {
            using var font = await PlatformInterop.LoadFontAsync(file);
            using var content = new MemoryStream(font.GetPropertyAsByteArray(PlatformInterop.FontContentProperty) ?? []);
            if (_fonts.TryAddGlyphTypeface(content, out _))
                Changed?.Invoke();
        }
        catch (JSException ex)
        {
            _requested.Remove(file);
            _logger.LogWarning(ex, "The font {File} could not be loaded", file);
        }
    }
}
