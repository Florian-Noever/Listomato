using Avalonia.Headless.XUnit;

using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.VocabularyServ;
using Listomato.ViewModels;

using Microsoft.Extensions.DependencyInjection;

namespace Listomato.Tests.ViewModels;

public sealed class MainViewModelTests : IDisposable
{
    private readonly MemoryAppDataStore _store = new();
    private readonly FixedTimeProvider _clock = new(new DateTimeOffset(2026, 12, 27, 18, 30, 0, TimeSpan.Zero));
    private readonly List<ServiceProvider> _apps = [];

    public void Dispose() => _apps.ForEach(app => app.Dispose());

    [AvaloniaFact]
    public async Task Start_WithoutAStoredList_ShowsAnEmptyListInTheLanguageOfTheDevice()
    {
        var german = await StartAsync(TestServices.German);
        var english = await StartAsync(TestServices.English);

        Assert.Equal(("Einkaufsliste", "0 offen", true), (german.Header.Title, german.Header.CountText, german.List.IsEmpty));
        Assert.Equal(("Shopping list", "0 open", true), (english.Header.Title, english.Header.CountText, english.List.IsEmpty));
    }

    [AvaloniaFact]
    public async Task Add_SeveralItems_SortsThemIntoDepartments()
    {
        var main = await StartAsync();

        Add(main, "Klopapier", "Tomaten", "Zaubertrank für Oma", "Milch", "Bananen");

        Assert.Equal(["Obst & Gemüse: Tomaten, Bananen", "Kühlregal: Milch", "Haushalt: Klopapier", "Sonstiges: Zaubertrank für Oma"], Describe(main));
        Assert.Equal("5 offen", main.Header.CountText);
        Assert.False(main.List.IsEmpty);
    }

    [AvaloniaFact]
    public async Task Add_Item_ClearsTheInputAndItsSuggestions()
    {
        var main = await StartAsync();

        Add(main, "Tomaten");

        Assert.Equal("", main.Entry.Input);
        Assert.Empty(main.Entry.Suggestions);
    }

    [AvaloniaFact]
    public async Task Check_Item_MovesItBelowTheDepartmentsAndBack()
    {
        var main = await StartAsync();
        Add(main, "Tomaten", "Milch");
        var tomatoes = main.List.Sections[0].Items[0];

        tomatoes.IsChecked = true;
        var checkedList = Describe(main);
        var checkedCount = main.Header.CountText;
        tomatoes.IsChecked = false;

        Assert.Equal(["Kühlregal: Milch", "Erledigt: Tomaten"], checkedList);
        Assert.Equal("1 offen · 1 erledigt", checkedCount);
        Assert.Equal(["Obst & Gemüse: Tomaten", "Kühlregal: Milch"], Describe(main));
    }

    [AvaloniaFact]
    public async Task Start_WithAStoredList_ShowsItAsItWasLeft()
    {
        var main = await StartAsync();
        Add(main, "Tomaten", "Milch");
        main.List.Sections[1].Items[0].IsChecked = true;
        await _apps[^1].GetRequiredService<IShoppingListService>().FlushAsync();

        var restarted = await StartAsync();

        Assert.Equal(["Obst & Gemüse: Tomaten", "Erledigt: Milch"], Describe(restarted));
    }

    [AvaloniaFact]
    public async Task Input_StartOfAWord_OffersSuggestionsWithTheirSymbols()
    {
        var main = await StartAsync();

        main.Entry.Input = "to";

        Assert.Equal("Tomaten", main.Entry.Suggestions[0].Text);
        Assert.All(main.Entry.Suggestions, suggestion => Assert.NotNull(suggestion.Icon));
    }

    [AvaloniaFact]
    public async Task AddSuggestion_AddsItInsteadOfWhatWasTyped()
    {
        var main = await StartAsync();
        main.Entry.Input = "to";

        main.Entry.AddSuggestionCommand.Execute(main.Entry.Suggestions[0]);

        Assert.Equal(["Obst & Gemüse: Tomaten"], Describe(main));
    }

    [AvaloniaFact]
    public async Task AddSuggestion_AfterAnAmount_AddsBoth()
    {
        var main = await StartAsync();
        main.Entry.Input = "2 kg kart";

        main.Entry.AddSuggestionCommand.Execute(main.Entry.Suggestions[0]);

        var item = Assert.Single(main.List.Sections[0].Items);
        Assert.Equal(("Kartoffeln", "2 kg", "Kartoffeln, 2 kg"), (item.Name, item.AmountText, item.Description));
    }

    [AvaloniaFact]
    public async Task Suggestions_WithoutText_AreWhatWasBoughtBeforeAndIsNotOpen()
    {
        var main = await StartAsync();
        Add(main, "Milch", "Brot", "Zaubertrank", "Eier");
        foreach (var item in main.List.Sections.SelectMany(section => section.Items).Where(item => item.Name != "Eier").ToList())
            item.IsChecked = true;
        var rightAfter = main.Entry.Suggestions.Count;
        await Task.WhenAll(_apps[^1].GetRequiredService<IVocabularyService>().FlushAsync(), _apps[^1].GetRequiredService<IShoppingListService>().FlushAsync());
        _clock.Now += TimeSpan.FromDays(7);

        var nextWeek = await StartAsync();
        Add(nextWeek, "Milch");

        Assert.Equal(0, rightAfter);
        Assert.Equal(["Brot", "Zaubertrank"], nextWeek.Entry.Suggestions.Select(suggestion => suggestion.Text).Order());
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Add_WithoutText_IsDisabled(string input)
    {
        var main = await StartAsync();

        main.Entry.Input = input;

        Assert.False(main.Entry.AddCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task Add_UnknownItem_HasNoSymbol()
    {
        var main = await StartAsync();

        Add(main, "Zaubertrank für Oma", "Strauchtomaten");

        Assert.Null(main.List.Sections[1].Items[0].Icon);
        Assert.NotNull(main.List.Sections[0].Items[0].Icon);
    }

    private async Task<MainViewModel> StartAsync(string language = TestServices.German)
    {
        var app = TestServices.Create(language, _store, _clock);
        _apps.Add(app);
        await App.LoadStoredStateAsync(app);
        return app.GetRequiredService<MainViewModel>();
    }

    private static void Add(MainViewModel main, params string[] items)
    {
        foreach (var item in items)
        {
            main.Entry.Input = item;
            main.Entry.AddCommand.Execute(null);
        }
    }

    private static string[] Describe(MainViewModel main) => [.. main.List.Sections.Select(section => $"{section.Name}: {string.Join(", ", section.Items.Select(item => item.Name))}")];
}
