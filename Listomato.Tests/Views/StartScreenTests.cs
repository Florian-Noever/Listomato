using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;

namespace Listomato.Tests.Views;

/// <summary>Browsers and Android show their start screens before the app can draw, so those files repeat colours of its theme.</summary>
public sealed class StartScreenTests
{
    private const string Folder = "StartScreens";
    private const string Light = nameof(ThemeVariant.Light);
    private const string Dark = nameof(ThemeVariant.Dark);
    private const string Background = "Md3Surface";
    private const string Text = "Md3OnSurface";

    [AvaloniaTheory]
    [InlineData("app.css", Light, Background)]
    [InlineData("app.css", Light, Text)]
    [InlineData("app.css", Dark, Background)]
    [InlineData("app.css", Dark, Text)]
    [InlineData("index.html", Light, Background)]
    [InlineData("index.html", Dark, Background)]
    [InlineData("manifest.webmanifest", Light, Background)]
    [InlineData("values/colors.xml", Light, Background)]
    [InlineData("values-night/colors.xml", Dark, Background)]
    public void StartScreen_HasTheColorsOfTheApp(string file, string theme, string color)
    {
        var variant = theme == Dark ? ThemeVariant.Dark : ThemeVariant.Light;
        var expected = Assert.IsType<Color>(Application.Current?.FindResource(variant, color));

        var content = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, Folder, file));

        Assert.Contains($"#{expected.ToUInt32() & 0xFFFFFF:x6}", content, StringComparison.OrdinalIgnoreCase);
    }
}
