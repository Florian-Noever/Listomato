namespace Listomato.Browser.Service;

/// <summary>Tells which font file of the web app has the characters of a script or language that Inter lacks.</summary>
internal static class WebFonts
{
    private const string Arabic = "arabic.ttf";
    private const string Bengali = "bengali.ttf";
    private const string Devanagari = "devanagari.ttf";
    private const string Hebrew = "hebrew.ttf";
    private const string Thai = "thai.ttf";
    private const string Japanese = "japanese.otf";
    private const string Korean = "korean.otf";
    private const string SimplifiedChinese = "simplified-chinese.otf";
    private const string TraditionalChinese = "traditional-chinese.otf";

    private static readonly Dictionary<string, string> _byLanguage = new()
    {
        ["ar"] = Arabic,
        ["bn"] = Bengali,
        ["he"] = Hebrew,
        ["hi"] = Devanagari,
        ["ja"] = Japanese,
        ["ko"] = Korean,
        ["th"] = Thai,
        ["zh-Hans"] = SimplifiedChinese,
        ["zh-Hant"] = TraditionalChinese,
    };

    private static readonly (int First, int Last, string File)[] _byCharacter =
    [
        (0x0590, 0x05FF, Hebrew),
        (0x0600, 0x08FF, Arabic),
        (0x0900, 0x097F, Devanagari),
        (0x0980, 0x09FF, Bengali),
        (0x0E00, 0x0E7F, Thai),
        (0x1100, 0x11FF, Korean),
        (0x3041, 0x30FF, Japanese),
        (0x3130, 0x318F, Korean),
        (0xAC00, 0xD7FF, Korean),
        (0xFB1D, 0xFB4F, Hebrew),
        (0xFB50, 0xFDFF, Arabic),
        (0xFE70, 0xFEFF, Arabic),
        (0xFF66, 0xFF9F, Japanese),
    ];

    private static readonly (int First, int Last)[] _chinese = [(0x2E80, 0x9FFF), (0xF900, 0xFAFF), (0xFF00, 0xFFEF)];

    public static string? FindForLanguage(string code) => _byLanguage.GetValueOrDefault(code);

    /// <summary>Finds the font for a character. Chinese ones look different in Japan and Taiwan, so the language of the app decides about them.</summary>
    public static string? FindForCharacter(int codepoint, string language)
    {
        if (_byCharacter.FirstOrDefault(range => codepoint >= range.First && codepoint <= range.Last).File is { } file)
            return file;

        return _chinese.Any(range => codepoint >= range.First && codepoint <= range.Last) ? FindForChinese(language) : null;
    }

    private static string FindForChinese(string language) => FindForLanguage(language) is (Japanese or TraditionalChinese) and var file ? file : SimplifiedChinese;
}
