using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace Listomato.Browser.Service;

/// <summary>The font of the app in the browser, which hides those of the device. Fonts for other scripts join it when they are needed.</summary>
internal sealed class WebFontCollection : EmbeddedFontCollection
{
    public WebFontCollection() : base(new Uri("fonts:Inter"), new Uri("avares://Listomato.Browser/Assets/Inter"))
    {
    }

    /// <summary>Raised with a character that none of the fonts has, only once for each script.</summary>
    public event Action<int>? CharacterMissing;

    protected override bool TryMatchCharacterFromPlatform(int codepoint, FontCollectionKey key, string? familyName, CultureInfo? culture, [NotNullWhen(true)] out GlyphTypeface? glyphTypeface)
    {
        CharacterMissing?.Invoke(codepoint);
        glyphTypeface = null;
        return false;
    }
}
