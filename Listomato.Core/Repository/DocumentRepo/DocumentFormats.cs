using Listomato.Core.Data.History;
using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Settings;
using Listomato.Core.Data.Vocabulary;

namespace Listomato.Core.Repository.DocumentRepo;

internal static class DocumentFormats
{
    public static DocumentFormat<ShoppingListFile> ShoppingLists { get; } = new("shopping-lists.json", DocumentJsonContext.Default.ShoppingListFile, ShoppingListFile.CurrentSchemaVersion);
    public static DocumentFormat<AppSettings> Settings { get; } = new("settings.json", DocumentJsonContext.Default.AppSettings, AppSettings.CurrentSchemaVersion);
    public static DocumentFormat<PersonalVocabulary> Vocabulary { get; } = new("vocabulary.json", DocumentJsonContext.Default.PersonalVocabulary, PersonalVocabulary.CurrentSchemaVersion);
    public static DocumentFormat<PurchaseHistory> History { get; } = new("history.json", DocumentJsonContext.Default.PurchaseHistory, PurchaseHistory.CurrentSchemaVersion);
}
