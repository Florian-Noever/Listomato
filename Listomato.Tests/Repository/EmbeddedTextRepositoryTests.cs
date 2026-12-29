using System.Globalization;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Repository.TextRepo;

namespace Listomato.Tests.Repository;

public sealed class EmbeddedTextRepositoryTests
{
    /// <summary>The first trip, and a trip in every month.</summary>
    private static readonly HashSet<string> _goalsInWords = ["first-trip", "every-month"];

    public static TheoryData<string> LanguageCodes => [.. new EmbeddedCatalogRepository().Languages.Select(language => language.Code)];

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void Load_EveryLanguageOfTheCatalogue_HasANameForEveryDepartment(string code)
        => Assert.Equal(Enum.GetValues<Department>(), new EmbeddedTextRepository().Load(code).Departments.Keys.Order());

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void Load_EveryLanguageOfTheCatalogue_NamesTheDaysOfTheWeek(string code)
    {
        var weekdays = new EmbeddedTextRepository().Load(code).Weekdays;

        Assert.Equal(Enum.GetValues<DayOfWeek>(), weekdays.Keys.Order());
        Assert.Equal(weekdays.Count, weekdays.Values.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void Load_EveryLanguageOfTheCatalogue_TellsWhatTheAchievementsTake(string code)
    {
        var achievements = new EmbeddedCatalogRepository().LoadAchievements();
        var texts = new EmbeddedTextRepository().Load(code).AchievementTexts;

        Assert.Equal(achievements.Select(achievement => achievement.Id), texts.Keys);
        Assert.Equal(texts.Count, texts.Values.Select(text => text.Name).Distinct().Count());
        Assert.All(achievements.Where(achievement => !_goalsInWords.Contains(achievement.Id)), achievement => Assert.Contains(achievement.Goal.ToString(CultureInfo.InvariantCulture), texts[achievement.Id].Goal));
    }

    [Fact]
    public void Load_UnknownLanguage_Throws() => Assert.Throws<ArgumentException>(() => new EmbeddedTextRepository().Load("xx"));
}
