using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Review;

namespace Listomato.Core.Repository.CatalogRepo;

public sealed class EmbeddedCatalogRepository : ICatalogRepository
{
    private const string ArticlesFile = "catalog/articles.json";
    private const string ShareNumbersFile = "catalog/share-numbers.json";
    private const string LetterCodesFile = "catalog/letter-codes.json";
    private const string AchievementsFile = "catalog/achievements.json";

    private const string LanguagesFile = "languages/languages.json";
    private const string WordsFile = "words.json";
    private const string ExtraWordsFile = "extra-words.json";
    private const string ReadingsFile = "readings.json";
    private const string PopularityFile = "popularity.json";
    private const string RulesFile = "rules.json";
    private const string MisspellingsFile = "misspellings.json";
    private const string OtherWordsFile = "other-words.json";
    private const string AmountsFile = "amounts.json";

    private static readonly Assembly _assembly = typeof(EmbeddedCatalogRepository).Assembly;

    private readonly Lazy<IReadOnlyDictionary<string, CatalogArticle>> _articles = new(LoadArticles);
    private readonly Lazy<IReadOnlyList<LanguageInfo>> _languages = new(static () => Read(LanguagesFile, CatalogJsonContext.Default.LanguageInfoArray));

    public IReadOnlyList<CatalogArticle> Articles => [.. _articles.Value.Values.OrderBy(article => article.Department)];

    public IReadOnlyList<LanguageInfo> Languages => _languages.Value;

    public LanguagePack LoadLanguage(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        if (!Languages.Any(language => language.Code == code))
            throw new ArgumentException($"The catalogue has no words for the language '{code}'.", nameof(code));

        return new LanguagePack
        {
            Code = code,
            Rules = Read(GetFile(code, RulesFile), CatalogJsonContext.Default.LanguageRules),
            Words = LoadWords(code),
            Readings = ReadOptional(GetFile(code, ReadingsFile), CatalogJsonContext.Default.DictionaryStringStringArray) ?? [],
            Misspellings = Read(GetFile(code, MisspellingsFile), CatalogJsonContext.Default.DictionaryStringString),
            OtherWords = Read(GetFile(code, OtherWordsFile), CatalogJsonContext.Default.StringArray),
            Amounts = Read(GetFile(code, AmountsFile), CatalogJsonContext.Default.AmountRules),
        };
    }

    public ShareCode LoadShareCode() => new(Read(ShareNumbersFile, CatalogJsonContext.Default.ShareNumbers), Read(LetterCodesFile, CatalogJsonContext.Default.StringArrayArray));

    public IReadOnlyList<Achievement> LoadAchievements() => Read(AchievementsFile, CatalogJsonContext.Default.AchievementArray);

    /// <summary>
    /// Loads the own words and those of Open Food Facts, which are kept apart because of their licence and which not every language has.
    /// An article has its own popularity in a language where it is bought more or less often than elsewhere.
    /// </summary>
    private CatalogWord[] LoadWords(string code)
    {
        var popularity = ReadOptional(GetFile(code, PopularityFile), CatalogJsonContext.Default.DictionaryStringInt32) ?? [];
        var articles = _articles.Value.ToDictionary(article => article.Key, article => popularity.TryGetValue(article.Key, out var here) ? article.Value with { Popularity = here } : article.Value);
        return
        [
            .. CreateWords(articles, Read(GetFile(code, WordsFile), CatalogJsonContext.Default.DictionaryStringStringArray), WordUse.Preferred, WordUse.Usual),
            .. CreateWords(articles, Read(GetFile(code, ExtraWordsFile), CatalogJsonContext.Default.DictionaryStringStringArray), WordUse.Rare, WordUse.Rare),
            .. CreateWords(articles, ReadOptional($"open-food-facts/{code}.json", CatalogJsonContext.Default.DictionaryStringStringArray) ?? [], WordUse.Rare, WordUse.Rare),
        ];
    }

    private static IEnumerable<CatalogWord> CreateWords(Dictionary<string, CatalogArticle> articles, Dictionary<string, string[]> words, WordUse first, WordUse others)
        => words.SelectMany(entry => entry.Value.Select((text, index) => new CatalogWord(text, articles[entry.Key], index == 0 ? first : others)));

    private static Dictionary<string, CatalogArticle> LoadArticles()
        => Read(ArticlesFile, CatalogJsonContext.Default.DictionaryStringArticleEntry)
            .ToDictionary(entry => entry.Key, entry => new CatalogArticle(entry.Key, entry.Value.Department, entry.Value.Icon, entry.Value.Popularity));

    private static string GetFile(string code, string file) => $"languages/{code}/{file}";

    private static T Read<T>(string name, JsonTypeInfo<T> type) where T : class
        => ReadOptional(name, type) ?? throw new InvalidOperationException($"The catalogue file '{name}' is missing or empty.");

    private static T? ReadOptional<T>(string name, JsonTypeInfo<T> type) where T : class
    {
        using var stream = _assembly.GetManifestResourceStream(name);
        return stream is null ? null : JsonSerializer.Deserialize(stream, type);
    }
}
