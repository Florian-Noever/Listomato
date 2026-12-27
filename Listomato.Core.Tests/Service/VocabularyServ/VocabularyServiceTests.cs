using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Vocabulary;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.VocabularyServ;

using Microsoft.Extensions.Logging.Abstractions;

namespace Listomato.Core.Tests.Service.VocabularyServ;

public sealed class VocabularyServiceTests
{
    private static readonly ArticleMatcher _matcher = new(TestLanguage.CreateIndex(TestLanguage.German));

    private readonly MemoryAppDataStore _store = new();

    [Fact]
    public async Task SetLook_IsUsedForEveryFormOfTheWordAndAfterARestart()
    {
        var vocabulary = await CreateLoadedAsync();
        vocabulary.SetLook("Tomate", "ribbon", Department.Household);
        await vocabulary.FlushAsync();

        var looks = new LookService(_matcher, await CreateLoadedAsync());

        Assert.Equal(new ItemLook("ribbon", Department.Household), looks.GetLook("tomaten"));
        Assert.Equal(new ItemLook("tomato", Department.Produce), looks.GetRecognizedLook("tomaten"));
        Assert.Equal(new ItemLook("tomato", Department.Produce), looks.GetLook("Kirschtomaten"));
    }

    [Fact]
    public async Task SetLook_PartOfTheLook_LeavesTheRestToTheRecognizedArticle()
    {
        var vocabulary = await CreateLoadedAsync();
        var looks = new LookService(_matcher, vocabulary);

        vocabulary.SetLook("Milch", icon: null, Department.Pantry);
        vocabulary.SetLook("Zaubertrank", "teapot", department: null);

        Assert.Equal(new ItemLook("glass-of-milk", Department.Pantry), looks.GetLook("Milch"));
        Assert.Equal(new ItemLook("teapot", Department.Other), looks.GetLook("Zaubertrank"));
    }

    [Fact]
    public async Task Changed_IsRaisedOnlyWhenSomethingIsNew()
    {
        var vocabulary = await CreateLoadedAsync();
        var changes = 0;
        vocabulary.Changed += () => changes++;

        vocabulary.SetLook("Milch", "teapot", department: null);
        vocabulary.SetLook("milch", "teapot", department: null);

        Assert.Equal(1, changes);
    }

    private async Task<VocabularyService> CreateLoadedAsync()
    {
        var unreadable = new UnreadableDataService(_store, TimeProvider.System, NullLogger<UnreadableDataService>.Instance);
        var vocabulary = new VocabularyService(new JsonDocumentRepository<PersonalVocabulary>(_store, DocumentFormats.Vocabulary), _matcher, unreadable, NullLogger<VocabularyService>.Instance);
        await vocabulary.LoadAsync(TestContext.Current.CancellationToken);
        return vocabulary;
    }
}
