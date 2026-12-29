using Listomato.Core.Data.Lists;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.AmountServ;

public sealed class AmountServiceTests
{
    private static readonly AmountService _german = Create(TestLanguage.German);
    private static readonly AmountService _english = Create(TestLanguage.English);

    [Theory]
    [InlineData("2 kg Kartoffeln", "Kartoffeln", "2 kg")]
    [InlineData("500g Mehl", "Mehl", "500 g")]
    [InlineData("1,5 l Milch", "Milch", "1,5 l")]
    [InlineData("1.5l Milch", "Milch", "1,5 l")]
    [InlineData("3x Milch", "Milch", "3×")]
    [InlineData("3 x Milch", "Milch", "3×")]
    [InlineData("6 Eier", "Eier", "6×")]
    [InlineData("2 Packungen Nudeln", "Nudeln", "2 Packungen")]
    [InlineData("2 Pck. Nudeln", "Nudeln", "2 Packungen")]
    [InlineData("1 Packungen Nudeln", "Nudeln", "1 Packung")]
    [InlineData("2 x 500 g Nudeln", "Nudeln", "2 × 500 g")]
    [InlineData("2x500g Nudeln", "Nudeln", "2 × 500 g")]
    [InlineData("zwei Dosen Mais", "Mais", "2 Dosen")]
    [InlineData("ein Bund Petersilie", "Petersilie", "1 Bund")]
    [InlineData("Bund Petersilie", "Petersilie", "1 Bund")]
    [InlineData("Netz Zitronen", "Zitronen", "1 Netz")]
    [InlineData("eine Gurke", "Gurke", null)]
    [InlineData("1 Gurke", "Gurke", "1×")]
    [InlineData("1/2 Brot", "Brot", "½")]
    [InlineData("halbes Brot", "Brot", "½")]
    [InlineData("ein halbes Brot", "Brot", "½")]
    [InlineData("2 halbe Hähnchen", "halbe Hähnchen", "2×")]
    [InlineData("einen halben Liter Milch", "Milch", "0,5 l")]
    [InlineData("1 1/2 kg Kartoffeln", "Kartoffeln", "1,5 kg")]
    [InlineData("1½ kg Kartoffeln", "Kartoffeln", "1,5 kg")]
    [InlineData("anderthalb Kilo Kartoffeln", "Kartoffeln", "1,5 kg")]
    [InlineData("fünfhundert Gramm Mehl", "Mehl", "500 g")]
    [InlineData("2 EL Olivenöl", "Olivenöl", "2 EL")]
    [InlineData("eine Prise Salz", "Salz", "1 Prise")]
    [InlineData("0,5 kg Hackfleisch", "Hackfleisch", "0,5 kg")]
    [InlineData("Kartoffeln 2 kg", "Kartoffeln", "2 kg")]
    [InlineData("Milch 3x", "Milch", "3×")]
    [InlineData("Milch (2x)", "Milch", "2×")]
    [InlineData("Milch x2", "Milch", "2×")]
    [InlineData("Milch x 2", "Milch", "2×")]
    [InlineData("x2 Milch", "Milch", "2×")]
    [InlineData("Milch×2", "Milch", "2×")]
    [InlineData("Milch*2", "Milch", "2×")]
    [InlineData("Milch:2l", "Milch", "2 l")]
    [InlineData("Milch - 2 l", "Milch", "2 l")]
    [InlineData("Nudeln Packung", "Nudeln", "1 Packung")]
    [InlineData("7up 1,5 l", "7up", "1,5 l")]
    [InlineData("1/2kg Hackfleisch", "Hackfleisch", "0,5 kg")]
    [InlineData("½kg Hackfleisch", "Hackfleisch", "0,5 kg")]
    [InlineData("kg 2 Kartoffeln", "Kartoffeln", "2 kg")]
    [InlineData("Mehl 1 kg", "Mehl", "1 kg")]
    [InlineData("Mehl kg 1", "Mehl", "1 kg")]
    [InlineData("2-3 Tomaten", "Tomaten", "2-3")]
    [InlineData("2–3 kg Kartoffeln", "Kartoffeln", "2–3 kg")]
    [InlineData("Tomaten 2-3", "Tomaten", "2-3")]
    [InlineData("2 Riegel", "Riegel", "2×")]
    [InlineData("Salz n.B.", "Salz", "n. B.")]
    [InlineData("Eier, 10 Stück", "Eier", "10 Stück")]
    [InlineData("Eier 10", "Eier", "10×")]
    [InlineData("Cola 2 x 1,5 l", "Cola", "2 × 1,5 l")]
    [InlineData("3 Zaubertränke", "Zaubertränke", "3×")]
    [InlineData("ein paar Äpfel", "Äpfel", "ein paar")]
    [InlineData("2 Paar Socken", "Socken", "2 Paar")]
    [InlineData("etwas Petersilie", "Petersilie", "etwas")]
    public void Split_GermanEntryWithAnAmount_TakesItOff(string entry, string name, string? amount) => AssertSplit(_german, entry, name, amount);

    [Theory]
    [InlineData("2 lbs potatoes", "potatoes", "2 lb")]
    [InlineData("1.5 l milk", "milk", "1.5 l")]
    [InlineData("a can of tomatoes", "tomatoes", "1 can")]
    [InlineData("can of tomatoes", "tomatoes", "1 can")]
    [InlineData("two loaves of bread", "bread", "2 loaves")]
    [InlineData("half a cucumber", "cucumber", "½")]
    [InlineData("half a pound of beef", "beef", "0.5 lb")]
    [InlineData("a quarter pound of ham", "ham", "0.25 lb")]
    [InlineData("a pound and a half of beef", "beef", "1.5 lb")]
    [InlineData("two and a half pounds of beef", "beef", "2.5 lb")]
    [InlineData("1 1/2 lbs beef", "beef", "1.5 lb")]
    [InlineData("beef 1½ lbs", "beef", "1.5 lb")]
    [InlineData("salt to taste", "salt", "to taste")]
    [InlineData("two hundred grams of flour", "flour", "200 g")]
    [InlineData("1 1/2 cups of flour", "flour", "1.5 cups")]
    [InlineData("2 can openers", "can openers", "2×")]
    [InlineData("2 cans tomatoes", "tomatoes", "2 cans")]
    [InlineData("6 rolls", "rolls", "6×")]
    [InlineData("1 bag of trash bags", "trash bags", "1 bag")]
    [InlineData("a cucumber", "cucumber", null)]
    [InlineData("a few apples", "apples", "a few")]
    [InlineData("a couple of lemons", "lemons", "a couple")]
    [InlineData("a dozen eggs", "eggs", "1 dozen")]
    [InlineData("milk 3x", "milk", "3×")]
    public void Split_EnglishEntryWithAnAmount_TakesItOff(string entry, string name, string? amount) => AssertSplit(_english, entry, name, amount);

    public static TheoryData<string, string, string, string> Entries => TestLanguage.ReadAmounts("amounts.txt");

    [Theory]
    [MemberData(nameof(Entries))]
    public void Split_EntryOfAnyLanguage_TakesTheAmountOff(string language, string entry, string name, string amount)
        => AssertSplit(Create(language), entry, name, amount.Length == 0 ? null : amount);

    [Theory]
    [InlineData("Milch")]
    [InlineData("7up")]
    [InlineData("Vitamin D3")]
    [InlineData("Vitamin B 12")]
    [InlineData("Milch 3,5 %")]
    [InlineData("1,5 % Milch")]
    [InlineData("2 kg")]
    [InlineData("4711")]
    [InlineData("Paket abholen")]
    [InlineData("Dose")]
    [InlineData("Windeln Größe 4")]
    [InlineData("Wein 2019")]
    [InlineData("0 Cola")]
    [InlineData("Schrauben 4 x 40")]
    [InlineData("Schrauben 4x40")]
    [InlineData("Zauberer Dose")]
    [InlineData("Windeln Größe 4-5")]
    [InlineData("Handschuhe L 2")]
    public void Split_EntryWithoutAnAmount_KeepsItWhole(string entry) => AssertSplit(_german, entry, entry, null);

    [Theory]
    [InlineData("can opener")]
    [InlineData("box cutter")]
    [InlineData("corn can")]
    public void Split_EnglishCompoundWithAUnit_KeepsItWhole(string entry) => AssertSplit(_english, entry, entry, null);

    [Theory]
    [InlineData("2 kg kar", "kar", "2 kg")]
    [InlineData("Dose ma", "ma", "1 Dose")]
    [InlineData("3x m", "m", "3×")]
    [InlineData("ein paar ä", "ä", "ein paar")]
    [InlineData("2 kg", "2 kg", null)]
    [InlineData("7u", "7u", null)]
    [InlineData("Dose", "Dose", null)]
    [InlineData("Kartoffeln 2 k", "Kartoffeln 2 k", null)]
    public void SplitUnfinished_WhatIsStillTyped_TakesItOffTheStart(string entry, string name, string? amount) => AssertParsed(_german, _german.SplitUnfinished(entry), name, amount);

    [Theory]
    [InlineData("2 kg", "2 kg")]
    [InlineData("3", "3×")]
    [InlineData("5 Flaschen", "5 Flaschen")]
    [InlineData("ein paar", "ein paar")]
    [InlineData("x2", "2×")]
    [InlineData("1 1/2", "1,5×")]
    [InlineData("  ", null)]
    public void Parse_Text_ReadsWhatItCan(string text, string? expected) => Assert.Equal(expected, _german.Parse(text) is { } amount ? _german.Format(amount) : null);

    [Theory]
    [InlineData("2 kg", "1 kg", "3 kg")]
    [InlineData("500 g", "1 kg", "1,5 kg")]
    [InlineData("1 l", "250 ml", "1,25 l")]
    [InlineData("2", "3", "5×")]
    [InlineData("1 Dose", "2 Dosen", "3 Dosen")]
    [InlineData("2 x 500 g", "1 x 500 g", "3 × 500 g")]
    [InlineData("2 kg", "1 Netz", "2 kg + 1 Netz")]
    [InlineData("ein paar", "2", "ein paar + 2×")]
    [InlineData("ein paar", "ein paar", "ein paar")]
    public void Add_TwoAmounts_SumsThemWhenTheirUnitsGoTogether(string first, string second, string expected)
    {
        var sum = _german.Add(Read(_german, first), Read(_german, second));

        Assert.Equal(expected, _german.Format(sum));
    }

    private static AmountService Create(string language)
        => new(TestLanguage.Load(language), new ArticleMatcher(TestLanguage.GetIndex(language)));

    [Theory]
    [InlineData("2 Dosen", "2", "can")]
    [InlineData("1,5 kg", "1,5", "kg")]
    [InlineData("½ kg", "0,5", "kg")]
    [InlineData("3x", "3", null)]
    [InlineData("2 x 500 g", "2 × 500", "g")]
    [InlineData("2-3 kg", "2-3", "kg")]
    [InlineData("2-3", "2-3", null)]
    [InlineData("ein paar", "ein paar", null)]
    [InlineData("genug für zwei Kuchen", "genug für zwei Kuchen", null)]
    public void Separate_Amount_TakesTheUnitOff(string amount, string text, string? unit)
        => Assert.Equal(new AmountParts(text, unit), _german.Separate(Read(_german, amount)));

    [Theory]
    [InlineData("2", "can", "2 Dosen")]
    [InlineData("0,5", "kg", "0,5 kg")]
    [InlineData("2 x 500", "g", "2 × 500 g")]
    [InlineData("2-3", "can", "2-3 Dosen")]
    [InlineData("ein paar", "can", "ein paar Dosen")]
    [InlineData("", "can", "1 Dose")]
    [InlineData("3", null, "3×")]
    [InlineData("ein paar", null, "ein paar")]
    [InlineData("500 g", "can", "500 g")]
    [InlineData("", null, null)]
    public void Combine_TextAndUnit_MakesOneAmountOfThem(string text, string? unit, string? expected)
        => Assert.Equal(expected, _german.Combine(new AmountParts(text, unit)) is { } amount ? _german.Format(amount) : null);

    [Theory]
    [InlineData("de", "", "Dose")]
    [InlineData("de", "1", "Dose")]
    [InlineData("de", "2", "Dosen")]
    [InlineData("de", "1-2", "Dosen")]
    [InlineData("de", "ein paar", "Dosen")]
    [InlineData("pl", "2", "puszki")]
    [InlineData("pl", "2 × 5", "puszek")]
    [InlineData("pl", "4-5", "puszek")]
    [InlineData("pl", "kilka", "puszek")]
    public void GetUnitName_BehindAText_TakesTheFormOfItsNumber(string language, string text, string expected)
        => Assert.Equal(expected, Create(language).GetUnitName("can", text));

    [Fact]
    public void Units_LeaveOutWhatIsForeign()
    {
        Assert.Contains("pfund", _german.Units);
        Assert.DoesNotContain("gallon", _german.Units);
        Assert.Contains("gallon", _english.Units);
    }

    [Theory]
    [MemberData(nameof(TestLanguage.Codes), MemberType = typeof(TestLanguage))]
    public void Units_OfAnyLanguage_CanBeChosenAndTakenOffAgain(string language)
    {
        var amounts = Create(language);
        var names = amounts.Units.Select(unit => amounts.GetUnitName(unit, "")).ToList();

        Assert.Empty(new[] { "g", "kg", "ml", "l", "piece", "bottle" }.Except(amounts.Units));
        Assert.Equal(names.Distinct(), names);
        Assert.All(amounts.Units, unit =>
        {
            var (parts, amount) = (new AmountParts("2", unit), new Amount(2, unit));

            Assert.Equal(amount, amounts.Combine(parts));
            Assert.Equal(parts, amounts.Separate(Read(amounts, amounts.Format(amount))));
        });
    }

    private static Amount Read(AmountService amounts, string text) => amounts.Parse(text) ?? throw new ArgumentException($"'{text}' is no amount.", nameof(text));

    private static void AssertSplit(AmountService amounts, string entry, string name, string? amount) => AssertParsed(amounts, amounts.Split(entry), name, amount);

    private static void AssertParsed(AmountService amounts, ParsedEntry parsed, string name, string? amount)
        => Assert.Equal((name, amount), (parsed.Name, parsed.Amount is null ? null : amounts.Format(parsed.Amount)));
}
