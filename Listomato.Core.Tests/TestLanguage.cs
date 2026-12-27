using System.Collections.Concurrent;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests;

/// <summary>Builds the word recognition on the shipped catalogue and reads the cases it is tested with.</summary>
internal static class TestLanguage
{
    public const string German = "de";
    public const string English = "en";

    private static readonly EmbeddedCatalogRepository _catalog = new();
    private static readonly ConcurrentDictionary<string, LanguagePack> _languages = new();

    public static LanguagePack Load(string language) => _languages.GetOrAdd(language, _catalog.LoadLanguage);

    /// <summary>Builds an index of its own for every caller, as the stemmer in it is not safe to share between tests that run at the same time.</summary>
    public static WordIndex CreateIndex(string language) => new(Load(language));

    /// <summary>Reads lines such as "Tomte = tomato": what is typed, and the ids of the articles that are right for it.</summary>
    public static TheoryData<string, string[]> ReadCases(string language, string file)
    {
        var cases = new TheoryData<string, string[]>();
        foreach (var line in ReadLines(language, file))
        {
            var parts = line.Split('=', StringSplitOptions.TrimEntries);
            cases.Add(parts[0], parts[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        return cases;
    }

    public static string[] ReadLines(string language, string file)
        => File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "TestData", language, file));
}
