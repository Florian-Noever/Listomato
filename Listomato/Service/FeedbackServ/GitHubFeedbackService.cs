using System.Runtime.InteropServices;

using Listomato.Core.Service.LanguageServ;
using Listomato.Data;
using Listomato.Service.BrowserServ;

namespace Listomato.Service.FeedbackServ;

/// <summary>Turns feedback into issues on GitHub, which the user creates there.</summary>
public sealed class GitHubFeedbackService : IFeedbackService
{
    // Installed apps keep asking for this template and filling in this field, so neither may be renamed.
    private const string Form = "https://github.com/Florian-Noever/Listomato/issues/new?template=feedback.yml";
    private const string AppField = "app";

    private readonly IBrowserService _browser;
    private readonly ILanguageService _language;

    public GitHubFeedbackService(IBrowserService browser, ILanguageService language)
    {
        _browser = browser;
        _language = language;
    }

    public Task OpenFormAsync()
    {
        var app = $"{AppVersion.Current}, {RuntimeInformation.OSDescription}, {_language.Language.Code}";
        return _browser.OpenAsync(new Uri($"{Form}&{AppField}={Uri.EscapeDataString(app)}"));
    }
}
