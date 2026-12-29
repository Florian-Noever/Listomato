using Listomato.Core.Data.History;
using Listomato.Core.Data.Lists;
using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Tests.Service.HistoryServ;

public sealed class HistoryServiceTests
{
    [Fact]
    public async Task SetChecked_SeveralItemsInOneGo_AreOneTripAfterARestart()
    {
        var core = await TestCore.StartAsync();
        var start = core.Clock.Now;

        Tick(core, "Vollmilch");
        core.Clock.Now += TimeSpan.FromMinutes(20);
        Tick(core, "2 Brote");
        core.Clock.Now += TimeSpan.FromMinutes(100);
        Tick(core, "Zaubertrank");

        var trip = Assert.Single(GetTrips(await core.RestartAsync()));
        Assert.Equal((start, core.Clock.Now), (trip.Start, trip.End));
        Assert.Equal(["milk", "bread"], trip.Articles);
        Assert.Equal(["Zaubertrank"], trip.Others);
    }

    [Fact]
    public async Task SetChecked_AfterALongPause_StartsAnotherTrip()
    {
        var core = await TestCore.StartAsync();

        Tick(core, "Milch");
        core.Clock.Now += TimeSpan.FromHours(2);
        Tick(core, "Brot");

        Assert.Equal(["milk", "bread"], GetTrips(core).Select(trip => Assert.Single(trip.Articles)));
    }

    [Fact]
    public async Task SetChecked_TheSameThingAgain_CountsOnce()
    {
        var core = await TestCore.StartAsync();

        Tick(core, "Milch");
        Tick(core, "zaubertrank");
        core.Get<IShoppingListService>().CreateList("Baumarkt");
        Tick(core, "milch");
        Tick(core, "Zaubertrank");

        var trip = Assert.Single(GetTrips(core));
        Assert.Equal(["milk"], trip.Articles);
        Assert.Equal(["Zaubertrank"], trip.Others);
    }

    [Fact]
    public async Task SetChecked_TakenBackRightAway_WasNoPurchase()
    {
        var core = await TestCore.StartAsync();
        Tick(core, "Milch");
        var brot = Tick(core, "Brot");
        var potion = Tick(core, "Zaubertrank");

        core.Get<IEntryService>().SetChecked(brot, isChecked: false);
        core.Get<IEntryService>().SetChecked(potion, isChecked: false);

        var trip = Assert.Single(GetTrips(core));
        Assert.Equal(["milk"], trip.Articles.Concat(trip.Others));
    }

    [Fact]
    public async Task SetChecked_TheOnlyItemTakenBack_LeavesNoTrip()
    {
        var core = await TestCore.StartAsync();

        core.Get<IEntryService>().SetChecked(Tick(core, "Milch"), isChecked: false);

        Assert.Empty(GetTrips(core));
    }

    [Fact]
    public async Task SetChecked_OpenedToBuyItAgain_KeepsTheLastPurchase()
    {
        var core = await TestCore.StartAsync();
        var milk = Tick(core, "Milch");

        core.Clock.Now += TimeSpan.FromMinutes(30);
        core.Get<IEntryService>().SetChecked(milk, isChecked: false);

        Assert.Equal(["milk"], Assert.Single(GetTrips(core)).Articles);
    }

    [Fact]
    public async Task AddPurchase_NameWithASymbolOfTheUser_IsNotTheArticle()
    {
        var core = await TestCore.StartAsync();
        core.Get<IVocabularyService>().SetLook("Birne", "light-bulb", department: null);

        core.Get<IHistoryService>().AddPurchase("Birne");

        Assert.Equal(["Birne"], Assert.Single(GetTrips(core)).Others);
    }

    [Fact]
    public async Task AddSharing_CountsEachDayOnce()
    {
        var core = await TestCore.StartAsync();
        var history = core.Get<IHistoryService>();

        history.AddSharing();
        history.AddSharing();
        core.Clock.Now += TimeSpan.FromDays(1);
        history.AddSharing();

        Assert.Equal([new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 28)], (await core.RestartAsync()).Get<IHistoryService>().Current.SharingDays);
    }

    [Fact]
    public async Task Clear_ForgetsEverythingUntilItIsRestored()
    {
        var core = await TestCore.StartAsync();
        var history = core.Get<IHistoryService>();
        Tick(core, "Milch");
        history.AddSharing();

        var before = history.Clear();
        var cleared = (await core.RestartAsync()).Get<IHistoryService>().Current;
        history.Restore(before);

        Assert.Equal((0, 0), (cleared.Trips.Count, cleared.SharingDays.Count));
        Assert.Equal((1, 1), (history.Current.Trips.Count, history.Current.SharingDays.Count));
    }

    private static ShoppingItem Tick(TestCore core, string text)
    {
        var entries = core.Get<IEntryService>();
        var item = entries.Add(text).Added.Item;
        entries.SetChecked(item, isChecked: true);
        return core.Get<IShoppingListService>().Current.Items.First(other => other.Id == item.Id);
    }

    private static IReadOnlyList<ShoppingTrip> GetTrips(TestCore core) => core.Get<IHistoryService>().Current.Trips;
}
