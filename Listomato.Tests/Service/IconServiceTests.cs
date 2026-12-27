using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.LanguageServ;
using Listomato.Service.IconServ;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.Service;

public sealed class IconServiceTests : IDisposable
{
    private const int Size = 64;

    private readonly ServiceProvider _services = TestServices.Create();
    private readonly IIconService _icons;

    public IconServiceTests()
    {
        _icons = _services.GetRequiredService<IIconService>();
    }

    public void Dispose() => _services.Dispose();

    [AvaloniaFact]
    public void GetImage_EveryIconOfTheCatalogue_DrawsSomething()
    {
        var names = new EmbeddedCatalogRepository().LoadLanguage(LanguageService.FallbackCode).Words.Select(word => word.Article.Icon).Distinct();

        Assert.All(names, name => Assert.InRange(GetPaintedShare(_icons.GetImage(name)), 0.1, 0.95));
    }

    [AvaloniaFact]
    public void GetImage_SameIconTwice_SharesTheImage() => Assert.Same(_icons.GetImage("tomato"), _icons.GetImage("tomato"));

    [AvaloniaFact]
    public void GetImage_UnknownIcon_IsNull() => Assert.Null(_icons.GetImage("no-such-icon"));

    /// <summary>The share of the icon's square that is not transparent.</summary>
    private static double GetPaintedShare(IImage? image)
    {
        var control = new Image { Source = image, Width = Size, Height = Size };
        control.Measure(new Size(Size, Size));
        control.Arrange(new Rect(0, 0, Size, Size));
        using var bitmap = new RenderTargetBitmap(new PixelSize(Size, Size));
        bitmap.Render(control);

        var pixels = new uint[Size * Size];
        unsafe
        {
            fixed (uint* start = pixels)
                bitmap.CopyPixels(new PixelRect(0, 0, Size, Size), (nint)start, pixels.Length * sizeof(uint), Size * sizeof(uint));
        }

        return pixels.Count(pixel => pixel >> 24 != 0) / (double)pixels.Length;
    }
}
