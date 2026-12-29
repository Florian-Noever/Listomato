using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Tests.Service.EntryServ;

public sealed class EntryServiceTests
{
    [Fact]
    public async Task Add_AmountAndMistake_AreTakenCareOf()
    {
        var core = await TestCore.StartAsync();

        var result = core.Get<IEntryService>().Add("2 kg Kartofeln");

        Assert.Equal(new ParsedEntry("Kartofeln", new Amount(2, "kg")), result.Typed);
        Assert.Equal(["Kartoffeln: 2 kg"], Describe(core));
    }

    [Fact]
    public async Task KeepSpelling_BringsBackWhatWasTypedAndNeverCorrectsItAgain()
    {
        var core = await TestCore.StartAsync();
        var entries = core.Get<IEntryService>();
        core.Get<IShoppingListService>().Add("Tomaten");

        entries.KeepSpelling(entries.Add("3 Tomtaen"));
        var again = (await core.RestartAsync()).Get<IEntryService>().Add("Tomtaen");

        Assert.Equal(["Tomaten: ", "Tomtaen: 3×"], Describe(core));
        Assert.Null(again.Typed);
    }

    [Fact]
    public async Task Add_CorrectionsTurnedOff_KeepsTheMistake()
    {
        var core = await TestCore.StartAsync();
        core.Get<ISettingsService>().Update(settings => settings with { CorrectsMistakes = false });

        Assert.Null(core.Get<IEntryService>().Add("Tomtaen").Typed);
        Assert.Equal(["Tomtaen: "], Describe(core));
    }

    [Theory]
    [InlineData("it", "Pesche", "Pesce")]
    [InlineData("nl", "Pepers", "Peper")]
    [InlineData("cs", "Máslo", "Mašle")]
    public async Task Add_AnotherArticleWithTheSameStem_IsAnItemOfItsOwn(string language, string listed, string name)
    {
        var core = await TestCore.StartAsync(language);
        core.Get<IEntryService>().Add(listed);

        core.Get<IEntryService>().Add(name);

        Assert.Equal([$"{listed}: ", $"{name}: "], Describe(core));
    }

    [Fact]
    public async Task SetChecked_CountsAsAPurchaseOnlyWhenTickedOff()
    {
        var core = await TestCore.StartAsync();
        var entries = core.Get<IEntryService>();
        var milk = entries.Add("Milch").Added.Item;

        entries.SetChecked(milk, isChecked: true);
        core.Clock.Now += TimeSpan.FromDays(1);
        entries.SetChecked(milk, isChecked: true);
        entries.SetChecked(milk, isChecked: false);

        Assert.Equal(1, core.Get<IVocabularyService>().Find("Milch")?.Purchases);
        Assert.False(Assert.Single(core.Get<IShoppingListService>().Current.Items).IsChecked);
    }

    private static IEnumerable<string> Describe(TestCore core)
        => core.Get<IShoppingListService>().Current.Items.Select(item => $"{item.Name}: {(item.Amount is null ? "" : core.Get<IAmountService>().Format(item.Amount))}");
}
