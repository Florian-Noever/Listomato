using Listomato.Core.Data.Catalog;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Tests.Service.VocabularyServ;

public sealed class VocabularyServiceTests
{
    [Fact]
    public async Task SetLook_IsUsedForEveryFormOfTheWordAndAfterARestart()
    {
        var core = await TestCore.StartAsync();
        core.Get<IVocabularyService>().SetLook("Tomate", "ribbon", Department.Household);

        var looks = (await core.RestartAsync()).Get<ILookService>();

        Assert.Equal(new ItemLook("ribbon", Department.Household), looks.GetLook("tomaten"));
        Assert.Equal(new ItemLook("tomato", Department.Produce), looks.GetRecognizedLook("tomaten"));
        Assert.Equal(new ItemLook("tomato", Department.Produce), looks.GetLook("Kirschtomaten"));
    }

    [Fact]
    public async Task SetLook_PartOfTheLook_LeavesTheRestToTheRecognizedArticle()
    {
        var core = await TestCore.StartAsync();
        var looks = core.Get<ILookService>();

        core.Get<IVocabularyService>().SetLook("Milch", icon: null, Department.Pantry);
        core.Get<IVocabularyService>().SetLook("Zaubertrank", "teapot", department: null);

        Assert.Equal(new ItemLook("glass-of-milk", Department.Pantry), looks.GetLook("Milch"));
        Assert.Equal(new ItemLook("teapot", Department.Other), looks.GetLook("Zaubertrank"));
    }

    [Fact]
    public async Task Changed_IsRaisedOnlyWhenSomethingIsNew()
    {
        var vocabulary = (await TestCore.StartAsync()).Get<IVocabularyService>();
        var changes = 0;
        vocabulary.Changed += () => changes++;

        vocabulary.SetLook("Milch", "teapot", department: null);
        vocabulary.SetLook("milch", "teapot", department: null);
        vocabulary.Remember("Milch");
        vocabulary.Remember("Zaubertrank");
        vocabulary.Remember("zaubertrank");

        Assert.Equal(2, changes);
    }

    [Fact]
    public async Task CountPurchase_SoonAfterTheLastOne_IsTheSamePurchase()
    {
        var core = await TestCore.StartAsync();
        var vocabulary = core.Get<IVocabularyService>();

        vocabulary.CountPurchase("Milch");
        vocabulary.CountPurchase("Milch");
        core.Clock.Now += TimeSpan.FromDays(1);
        vocabulary.CountPurchase("milch");

        Assert.Equal((2, core.Clock.Now), (vocabulary.Find("Milch")?.Purchases, vocabulary.Find("Milch")?.LastPurchase));
    }

    [Fact]
    public async Task GetHabits_PutsWhatIsBoughtOftenAndLatelyFirst()
    {
        var core = await TestCore.StartAsync();
        var vocabulary = core.Get<IVocabularyService>();

        Buy("Sonnencreme", "Sonnencreme", "Sonnencreme", "Sonnencreme");
        core.Clock.Now += TimeSpan.FromDays(300);
        Buy("Brot", "Milch", "Milch");
        Buy("Eier");
        vocabulary.Remember("Zaubertrank");

        Assert.Equal(["Milch", "Brot", "Sonnencreme"], vocabulary.GetHabits().Select(word => word.Name));

        void Buy(params string[] names)
        {
            foreach (var name in names)
            {
                core.Clock.Now += TimeSpan.FromDays(1);
                vocabulary.CountPurchase(name);
            }
        }
    }
}
