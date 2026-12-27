using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Settings;

namespace Listomato.Core.Repository.DocumentRepo;

internal static class DocumentFormats
{
    public static DocumentFormat<ShoppingListFile> ShoppingLists { get; } = new("shopping-lists.json", DocumentJsonContext.Default.ShoppingListFile, ShoppingListFile.CurrentSchemaVersion);
    public static DocumentFormat<AppSettings> Settings { get; } = new("settings.json", DocumentJsonContext.Default.AppSettings, AppSettings.CurrentSchemaVersion);
}
