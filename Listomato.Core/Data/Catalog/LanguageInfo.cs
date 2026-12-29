namespace Listomato.Core.Data.Catalog;

/// <summary>A language the app speaks.</summary>
public sealed record LanguageInfo
{
    /// <summary>The code of the language, such as "de" or "pt-BR", after which its folder is named.</summary>
    public required string Code { get; init; }

    /// <summary>What the language calls itself.</summary>
    public required string Name { get; init; }

    /// <summary>Other codes devices have for it, such as "zh-TW" for "zh-Hant". A code without a region stands for all regions that are not listed anywhere.</summary>
    public IReadOnlyList<string> Also { get; init; } = [];

    public bool IsRightToLeft { get; init; }

    public bool IsCalled(string code) => Also.Append(Code).Contains(code, StringComparer.OrdinalIgnoreCase);
}
