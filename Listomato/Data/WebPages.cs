namespace Listomato.Data;

/// <summary>Pages that the app links to.</summary>
public static class WebPages
{
    public static Uri PrivacyPolicy { get; } = new("https://github.com/Florian-Noever/Listomato/blob/main/PRIVACY.md");
    public static Uri OpenFoodFacts { get; } = new("https://openfoodfacts.org");
    public static Uri OpenDatabaseLicense { get; } = new("https://opendatacommons.org/licenses/odbl/1-0/");
}
