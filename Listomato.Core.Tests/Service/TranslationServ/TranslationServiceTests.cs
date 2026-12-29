using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Tests.Service.TranslationServ;

public sealed class TranslationServiceTests
{
    [Fact]
    public async Task Language_Changed_TranslatesWhatTheCatalogueKnows()
    {
        var german = await TestCore.StartAsync(TestLanguage.German);
        german.Get<IEntryService>().Add("2 Dosen Mais");
        german.Get<IEntryService>().Add("reife Tomaten");
        german.Get<IShoppingListService>().CreateList("Grillabend");
        var milk = german.Get<IEntryService>().Add("Milch").Added.Item;
        german.Get<IEntryService>().SetChecked(milk, isChecked: true);
        await german.FlushAsync();

        var english = await TestCore.StartAsync(TestLanguage.English, german.Store, german.Clock);

        Assert.Equal(["Corn: 2 cans", "reife Tomaten: "], Describe(english, list: 0));
        Assert.Equal(["Milk: "], Describe(english, list: 1));
        Assert.Equal(1, english.Get<IVocabularyService>().Find("milk")?.Purchases);
    }

    [Fact]
    public async Task Language_ChangedFromOneWithCountingWords_KeepsOnlyTheNumber()
    {
        var japanese = await TestCore.StartAsync("ja");
        japanese.Get<IEntryService>().Add("きゅうり3本");
        japanese.Get<IEntryService>().Add("牛乳2パック");
        await japanese.FlushAsync();

        var english = await TestCore.StartAsync(TestLanguage.English, japanese.Store, japanese.Clock);

        Assert.Equal(["Cucumber: 3×", "Milk: 2 packs"], Describe(english, list: 0));
    }

    [Fact]
    public async Task Language_ChangedInTheSettings_IsUsedAfterARestart()
    {
        var core = await TestCore.StartAsync(TestLanguage.German);
        core.Get<IEntryService>().Add("Milch");
        core.Get<ISettingsService>().Update(settings => settings with { Language = TestLanguage.English });

        var english = await core.RestartAsync();
        english.Get<ISettingsService>().Update(settings => settings with { Language = null });
        var german = await english.RestartAsync();

        Assert.Equal(["Milk: "], Describe(english, list: 0));
        Assert.Equal(["Milch: "], Describe(german, list: 0));
    }

    private static string[] Describe(TestCore core, int list)
        => [.. core.Get<IShoppingListService>().Lists[list].Items.Select(item => $"{item.Name}: {(item.Amount is null ? "" : core.Get<IAmountService>().Format(item.Amount))}")];
}
