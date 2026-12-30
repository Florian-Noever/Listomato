using System.Text.RegularExpressions;
using System.Web;

using Listomato.Data;
using Listomato.Service.BrowserServ;
using Listomato.Service.FeedbackServ;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Service;

public sealed partial class GitHubFeedbackServiceTests
{
    [Fact]
    public async Task OpenForm_FillsInTheFieldOfTheFormThatTellsAboutTheApp()
    {
        var page = await OpenFormAsync();
        var query = HttpUtility.ParseQueryString(page.Query);
        var form = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "IssueForms", query["template"] ?? ""), TestContext.Current.CancellationToken);
        var app = query["app"]?.Split(", ");

        Assert.Equal("https://github.com/Florian-Noever/Listomato/issues/new", page.GetLeftPart(UriPartial.Path));
        Assert.Equal(["message", "app"], IdPattern.Matches(form).Select(id => id.Groups[1].Value));
        Assert.Equal((AppVersion.Current, TestServices.German), (app?[0], app?[^1]));
    }

    private static async Task<Uri> OpenFormAsync()
    {
        var browser = new RecordingBrowserService();
        await using var services = TestServices.Create(configure: services => services.AddSingleton<IBrowserService>(browser));

        await services.GetRequiredService<IFeedbackService>().OpenFormAsync();

        return Assert.Single(browser.Pages);
    }

    [GeneratedRegex(@"^ +id: (\w+)\r?$", RegexOptions.Multiline)]
    private static partial Regex IdPattern { get; }
}
