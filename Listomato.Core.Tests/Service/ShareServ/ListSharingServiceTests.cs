using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.ShareServ;
using Listomato.Core.Service.ShoppingListServ;

namespace Listomato.Core.Tests.Service.ShareServ;

public sealed class ListSharingServiceTests
{
    private const string Address = "https://florian-noever.github.io/Listomato/#list=";

    [Fact]
    public async Task Read_LinkOfAList_ReturnsWhatIsStillToBeBought()
    {
        var core = await TestCore.StartAsync();
        core.Get<IShoppingListService>().CreateList("Grillabend am See");
        Add(core, "Tomaten", "2 kg Kartoffeln", "2 x 1,5 l Mineralwasser", "ein paar Äpfel", "0,125 l Sahne", "500 Servietten", "Geschenk für Oma", "🎁", "iPad-Hülle", "Crème fraîche", "Holzkohle");
        core.Get<IShoppingListService>().SetChecked(core.Get<IShoppingListService>().Current.Items[^1].Id, isChecked: true);

        var shared = Share(core, core);

        Assert.Equal("Grillabend am See", shared.Name);
        Assert.Equal(core.Get<IShoppingListService>().Current.Items.SkipLast(1).Select(item => new ParsedEntry(item.Name, item.Amount)), shared.Entries);
    }

    [Fact]
    public async Task Read_LinkFromAnotherLanguage_TranslatesArticlesAndUnits()
    {
        var german = await TestCore.StartAsync(TestLanguage.German);
        var english = await TestCore.StartAsync(TestLanguage.English);
        Add(german, "Tomaten", "2 Dosen Mais", "reife Bananen");

        var shared = Share(german, english);

        Assert.Null(shared.Name);
        Assert.Equal(["Tomatoes", "Corn", "reife Bananen"], shared.Entries.Select(entry => entry.Name));
        Assert.Equal("2 cans", english.Get<IAmountService>().Format(shared.Entries[1].Amount!));
    }

    /// <summary>Links stay in chats for years, and older versions of the app open them too, so neither direction may ever change.</summary>
    [Fact]
    public async Task Link_OfTheFirstVersion_NeverChanges()
    {
        const string link = Address + "H4zWwUGty31JgAAmycC4NQxJ4J3DTjN8Yl8lugaG-luOOvTce84Kb9g140RNIx4UgvW27VYYHH971t4JvP-EgMQ";
        var core = await TestCore.StartAsync();
        core.Get<IShoppingListService>().CreateList("Wocheneinkauf");
        Add(core, "Tomaten", "2,5 kg Kartoffeln", "6 x 1,5 l Mineralwasser", "ein paar Zaubertränke für Oma", "2 Dosen Mais", "Schuhcreme (schwarz)");
        var list = core.Get<IShoppingListService>().Current;

        var shared = core.Get<IListSharingService>().Read(link);

        Assert.Equal(link, core.Get<IListSharingService>().CreateLink(list));
        Assert.Equal("Wocheneinkauf", shared?.Name);
        Assert.Equal(list.Items.Select(item => new ParsedEntry(item.Name, item.Amount)), shared?.Entries);
    }

    [Fact]
    public async Task CreateLink_FortyArticles_IsShortEnoughForAnyMessageAndCode()
    {
        var core = await TestCore.StartAsync();
        Add(core, [.. TestLanguage.Load(TestLanguage.German).Words.Where(word => word.Use == Data.Catalog.WordUse.Preferred).OrderByDescending(word => word.Article.Popularity).Take(40).Select(word => word.Text)]);

        var link = core.Get<IListSharingService>().CreateLink(core.Get<IShoppingListService>().Current);

        Assert.InRange(link.Length - Address.Length, 1, 80);
    }

    [Theory]
    [InlineData("Schau mal: {0}")]
    [InlineData("{0} Danke!")]
    [InlineData("Milch\n{0}\nBrot")]
    public async Task Read_LinkInsideAMessage_FindsIt(string message)
    {
        var core = await TestCore.StartAsync();
        Add(core, "Tomaten");
        var link = core.Get<IListSharingService>().CreateLink(core.Get<IShoppingListService>().Current);

        var shared = core.Get<IListSharingService>().Read(string.Format(null, message, link));

        Assert.Equal("Tomaten", Assert.Single(shared!.Entries).Name);
    }

    [Fact]
    public async Task Read_DamagedLink_SaysSo()
    {
        var core = await TestCore.StartAsync();
        Add(core, "Tomaten", "Milch", "Zaubertrank");
        var link = core.Get<IListSharingService>().CreateLink(core.Get<IShoppingListService>().Current);

        Assert.All(
            [link[..^1], link[..^3], Address + "x", Address + link[Address.Length..].ToLowerInvariant()],
            damaged => Assert.False(Assert.Throws<ShareLinkException>(() => core.Get<IListSharingService>().Read(damaged)).IsFromNewerVersion));
    }

    [Fact]
    public async Task Read_LinkOfANewerVersion_AsksForAnUpdate()
    {
        var core = await TestCore.StartAsync();

        Assert.True(Assert.Throws<ShareLinkException>(() => core.Get<IListSharingService>().Read(Address + "IOA")).IsFromNewerVersion);
    }

    [Fact]
    public async Task Read_LinesOfAMessage_AreEntries()
    {
        var core = await TestCore.StartAsync();

        var shared = core.Get<IListSharingService>().Read("- [ ] 2 kg Kartoffeln\r\n- [x] Milch\n\n• Brot\n1. Eier\n---\n3 Zwiebeln");

        Assert.Equal(["Kartoffeln", "Milch", "Brot", "Eier", "Zwiebeln"], shared!.Entries.Select(entry => entry.Name));
        Assert.Equal((new Amount(2, "kg"), new Amount(3, null)), (shared.Entries[0].Amount, shared.Entries[^1].Amount));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n - \n")]
    public async Task Read_NothingToBuy_ReturnsNothing(string text) => Assert.Null((await TestCore.StartAsync()).Get<IListSharingService>().Read(text));

    private static void Add(TestCore core, params string[] entries)
    {
        foreach (var entry in entries)
            core.Get<IEntryService>().Add(entry);
    }

    private static SharedList Share(TestCore from, TestCore to)
    {
        var link = from.Get<IListSharingService>().CreateLink(from.Get<IShoppingListService>().Current);
        var shared = to.Get<IListSharingService>().Read(link);
        Assert.NotNull(shared);
        return shared;
    }
}
