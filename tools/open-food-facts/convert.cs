#:project ../../Listomato.Core/Listomato.Core.csproj
#:package Microsoft.Extensions.DependencyInjection
#:package Microsoft.Extensions.Logging

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Matching;
using Listomato.Core.Extensions;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.MatchingServ;

using Microsoft.Extensions.DependencyInjection;

const string OutputFolder = "third-party/open-food-facts";
const string LeftOutFile = "tools/open-food-facts/left-out.json";
const string LanguagesFolder = "languages";
string[] ownWordFiles = ["words.json", "extra-words.json"];

if (args is not [var downloads])
{
    Console.Error.WriteLine("Pass the folder that holds categories.full.json and ingredients.full.json.");
    return 1;
}

var selection = ReadJson(Path.Combine(OutputFolder, "articles.json"));
var leftOut = ReadJson(LeftOutFile);
var entries = selection.EnumerateObject()
    .SelectMany(taxonomy => ReadEntries(taxonomy, ReadJson(Path.Combine(downloads, taxonomy.Name + ".full.json"))))
    .ToArray();

foreach (var code in new EmbeddedCatalogRepository().Languages.Select(language => language.Code).Where(code => File.Exists(GetWordFile(code))))
{
    var words = new WordImport(code, ReadOwnWords(code), ReadNames(leftOut, code)).Collect(entries);
    WriteWords(GetWordFile(code), words);
    Console.WriteLine($"{code}: {words.Sum(article => article.Value.Count)} words for {words.Count} articles");
}

return 0;

static string GetWordFile(string code) => Path.Combine(OutputFolder, code + ".json");

HashSet<string> ReadOwnWords(string code)
    => [.. ownWordFiles.SelectMany(file => ReadJson(Path.Combine(LanguagesFolder, code, file)).EnumerateObject()).SelectMany(article => article.Value.Texts)];

static JsonElement ReadJson(string path) => JsonDocument.Parse(File.ReadAllBytes(path)).RootElement;

static IEnumerable<TaxonomyEntry> ReadEntries(JsonProperty selected, JsonElement taxonomy)
    => selected.Value.EnumerateObject().Select(entry => new TaxonomyEntry(entry.Value.Text, taxonomy.GetProperty(entry.Name)));

static HashSet<string> ReadNames(JsonElement json, string code)
    => json.TryGetProperty(code, out var names) ? [.. names.Texts] : [];

static void WriteWords(string path, IReadOnlyDictionary<string, List<string>> words)
{
    var lines = words.Select(article => $"  {Quote(article.Key)}: [{string.Join(", ", article.Value.Select(Quote))}]");
    File.WriteAllText(path, $"{{\n{string.Join(",\n", lines)}\n}}\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
}

static string Quote(string text) => $"\"{JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(text)}\"";

/// <summary>A selected category or ingredient with the article it belongs to.</summary>
internal sealed record TaxonomyEntry(string ArticleId, JsonElement Data)
{
    /// <summary>The name and the synonyms the entry has in a language.</summary>
    public IEnumerable<string> GetNames(string code)
        => [.. Read("name", code).Select(name => name.Text), .. Read("synonyms", code).SelectMany(names => names.Texts)];

    private IEnumerable<JsonElement> Read(string property, string code)
        => Data.TryGetProperty(property, out var languages) && languages.TryGetProperty(code, out var value) ? [value] : [];
}

/// <summary>Collects the names in a language that the app does not recognize by itself.</summary>
internal sealed partial class WordImport
{
    private const int MaxLength = 30;
    private const int MaxWords = 3;
    private const int MaxPluralEnding = 2;
    private const int MinSingularLength = 4;

    private readonly string _code;
    private readonly IReadOnlySet<string> _leftOut;
    private readonly IArticleMatcher _matcher;
    private readonly Dictionary<string, CatalogArticle> _articles;

    public WordImport(string code, IReadOnlySet<string> ownWords, IReadOnlySet<string> leftOut)
    {
        _code = code;
        _leftOut = leftOut;
        var catalog = new EmbeddedCatalogRepository();
        _articles = catalog.Articles.ToDictionary(article => article.Id);
        _matcher = CreateMatcher(catalog.LoadLanguage(code), ownWords);
    }

    public IReadOnlyDictionary<string, List<string>> Collect(IEnumerable<TaxonomyEntry> entries)
    {
        var words = new Dictionary<string, List<string>>();
        var keys = new HashSet<string>();
        foreach (var entry in entries)
            foreach (var name in entry.GetNames(_code).Select(Clean).Where(IsUsable))
                if (!IsRecognized(name, _articles[entry.ArticleId]) && keys.Add(_matcher.GetKey(name)))
                    GetWords(words, entry.ArticleId).Add(name);

        return _articles.Keys.Where(words.ContainsKey).ToDictionary(id => id, id => words[id]);
    }

    /// <summary>The app already has the words of the previous import, which must not keep them out of this one.</summary>
    private static IArticleMatcher CreateMatcher(LanguagePack language, IReadOnlySet<string> ownWords)
    {
        var ownLanguage = language with { Words = [.. language.Words.Where(word => ownWords.Contains(word.Text))] };
        return new ServiceCollection().AddLogging().AddListomatoCore().AddSingleton(ownLanguage).BuildServiceProvider().GetRequiredService<IArticleMatcher>();
    }

    private static string Clean(string name)
    {
        var text = name.Trim().Replace('’', '\'');
        return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
    }

    private bool IsUsable(string name)
        => name.Length <= MaxLength && Words().IsMatch(name) && name.Split(' ').Length <= MaxWords && !_leftOut.Contains(name);

    /// <summary>Whether the app finds the right symbol for the name or its singular by itself. A mistyped word does not count, as the app would correct it.</summary>
    private bool IsRecognized(string name, CatalogArticle article)
        => _matcher.Match(name) is { } match && (match.Kind <= MatchKind.Stem || IsAlike(match, article))
            || Enumerable.Range(1, MaxPluralEnding).Where(ending => name.Length - ending >= MinSingularLength).Any(ending => _matcher.Match(name[..^ending]) is { } singular && IsAlike(singular, article));

    private static bool IsAlike(ArticleMatch match, CatalogArticle article)
        => match.Kind != MatchKind.Typo && match.Word.Article.Department == article.Department;

    private static List<string> GetWords(Dictionary<string, List<string>> words, string articleId)
        => words.TryGetValue(articleId, out var known) ? known : words[articleId] = [];

    [GeneratedRegex(@"^\p{L}{2}[\p{L} '-]*$")]
    private static partial Regex Words();
}

internal static class JsonElementExtensions
{
    extension(JsonElement element)
    {
        public string Text => element.GetString() ?? throw new InvalidDataException("The file holds null where it needs a text.");

        public IEnumerable<string> Texts => element.EnumerateArray().Select(static item => item.Text);
    }
}
