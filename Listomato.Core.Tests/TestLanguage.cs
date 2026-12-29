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
    private static readonly ConcurrentDictionary<string, WordIndex> _indexes = new();

    public static TheoryData<string> Codes => [.. _catalog.Languages.Select(language => language.Code)];

    public static LanguagePack Load(string language) => _languages.GetOrAdd(language, _catalog.LoadLanguage);

    public static WordIndex GetIndex(string language) => _indexes.GetOrAdd(language, code => new WordIndex(Load(code)));

    /// <summary>Reads lines such as "Tomte = tomato" of every language: what is typed, and the ids of the articles that are right for it.</summary>
    public static TheoryData<string, string, string[]> ReadCases(string file)
    {
        var cases = new TheoryData<string, string, string[]>();
        foreach (var language in _catalog.Languages)
            foreach (var line in ReadLines(language.Code, file))
            {
                var parts = line.Split('=', StringSplitOptions.TrimEntries);
                cases.Add(language.Code, parts[0], parts[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            }

        return cases;
    }

    /// <summary>Reads lines such as "2 kg potatoes = potatoes | 2 kg" of every language: an entry, and the name and the amount it is split into.</summary>
    public static TheoryData<string, string, string, string> ReadAmounts(string file)
    {
        var amounts = new TheoryData<string, string, string, string>();
        foreach (var language in _catalog.Languages)
            foreach (var line in ReadLines(language.Code, file))
                if (line.Split(['=', '|'], StringSplitOptions.TrimEntries) is [var entry, var name, var amount])
                    amounts.Add(language.Code, entry, name, amount);
                else
                    throw new InvalidDataException($"'{line}' is no entry with its name and amount.");

        return amounts;
    }

    /// <summary>Reads lines that are a text each.</summary>
    public static TheoryData<string, string> ReadTexts(string file)
    {
        var texts = new TheoryData<string, string>();
        foreach (var language in _catalog.Languages)
            foreach (var line in ReadLines(language.Code, file))
                texts.Add(language.Code, line);

        return texts;
    }

    private static string[] ReadLines(string language, string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", language, file);
        return File.Exists(path) ? File.ReadAllLines(path) : [];
    }
}
