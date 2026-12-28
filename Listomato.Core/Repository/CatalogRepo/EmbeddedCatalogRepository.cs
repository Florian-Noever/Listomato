using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Repository.CatalogRepo;

public sealed class EmbeddedCatalogRepository : ICatalogRepository
{
    private const string ArticlesFile = "catalog/articles.json";
    private const string ShareNumbersFile = "catalog/share-numbers.json";
    private const string LanguagesFolder = "languages/";
    private const string WordsFile = "/words.json";
    private const string ExtraWordsFile = "/extra-words.json";
    private const string RulesFile = "/rules.json";
    private const string MisspellingsFile = "/misspellings.json";
    private const string OtherWordsFile = "/other-words.json";
    private const string AmountsFile = "/amounts.json";
    private const string OpenFoodFactsFile = "open-food-facts/{0}.json";

    private static readonly Assembly _assembly = typeof(EmbeddedCatalogRepository).Assembly;

    private readonly Lazy<IReadOnlyDictionary<string, CatalogArticle>> _articles = new(LoadArticles);

    public IReadOnlyList<CatalogArticle> Articles => [.. _articles.Value.Values.OrderBy(article => article.Department)];

    public IReadOnlyList<string> LanguageCodes { get; } = [.. _assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(LanguagesFolder, StringComparison.Ordinal) && name.EndsWith(WordsFile, StringComparison.Ordinal))
        .Select(name => name[LanguagesFolder.Length..^WordsFile.Length])];

    public LanguagePack LoadLanguage(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        if (!LanguageCodes.Contains(code))
            throw new ArgumentException($"The catalogue has no words for the language '{code}'.", nameof(code));

        var rules = Read(LanguagesFolder + code + RulesFile, CatalogJsonContext.Default.LanguageRules);
        var words = Read(LanguagesFolder + code + WordsFile, CatalogJsonContext.Default.DictionaryStringStringArray);
        var extraWords = Read(LanguagesFolder + code + ExtraWordsFile, CatalogJsonContext.Default.DictionaryStringStringArray);
        var misspellings = Read(LanguagesFolder + code + MisspellingsFile, CatalogJsonContext.Default.DictionaryStringString);
        var otherWords = Read(LanguagesFolder + code + OtherWordsFile, CatalogJsonContext.Default.StringArray);
        var amounts = Read(LanguagesFolder + code + AmountsFile, CatalogJsonContext.Default.AmountRules);
        return new LanguagePack(code, rules, [.. CreateWords(words, WordUse.Preferred, WordUse.Usual), .. CreateWords(extraWords, WordUse.Rare, WordUse.Rare), .. LoadOpenFoodFactsWords(code)], misspellings, otherWords, amounts);
    }

    public ShareNumbers LoadShareNumbers() => Read(ShareNumbersFile, CatalogJsonContext.Default.ShareNumbers);

    /// <summary>Loads the words that come from Open Food Facts and are kept apart because of their licence. A new language has none until they are converted.</summary>
    private IEnumerable<CatalogWord> LoadOpenFoodFactsWords(string code)
    {
        var name = string.Format(CultureInfo.InvariantCulture, OpenFoodFactsFile, code);
        return _assembly.GetManifestResourceInfo(name) is null ? [] : CreateWords(Read(name, CatalogJsonContext.Default.DictionaryStringStringArray), WordUse.Rare, WordUse.Rare);
    }

    private IEnumerable<CatalogWord> CreateWords(Dictionary<string, string[]> words, WordUse first, WordUse others)
        => words.SelectMany(entry => entry.Value.Select((text, index) => new CatalogWord(text, _articles.Value[entry.Key], index == 0 ? first : others)));

    private static Dictionary<string, CatalogArticle> LoadArticles()
        => Read(ArticlesFile, CatalogJsonContext.Default.DictionaryStringArticleEntry)
            .ToDictionary(entry => entry.Key, entry => new CatalogArticle(entry.Key, entry.Value.Department, entry.Value.Icon, entry.Value.Popularity));

    private static T Read<T>(string name, JsonTypeInfo<T> type)
    {
        using var stream = _assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"The catalogue file '{name}' is missing.");
        return JsonSerializer.Deserialize(stream, type) ?? throw new InvalidOperationException($"The catalogue file '{name}' is empty.");
    }
}
