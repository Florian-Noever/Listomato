using System.Xml.Linq;

using Listomato.Core.Data;
using Listomato.Core.Repository.DocumentRepo;

namespace Listomato.Core.Tests.Repository;

/// <summary>What Android copies to the backup of the phone. Each of the two files is for other versions of Android.</summary>
public sealed class BackupRulesTests
{
    /// <summary>Where the files of the app are, below the folder Android gives it.</summary>
    private const string Folder = $".config/{Constants.AppDataFolderName}";

    [Theory]
    [InlineData("backup_rules.xml")]
    [InlineData("data_extraction_rules.xml")]
    public void Backup_HoldsEveryDocumentButTheHistoryOfPurchases(string file)
    {
        var rules = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "BackupRules", file)).Descendants("include").Select(rule => (rule.Attribute("domain")?.Value, rule.Attribute("path")?.Value));

        Assert.Equal(
            [
                ("file", $"{Folder}/{DocumentFormats.ShoppingLists.Key}"),
                ("file", $"{Folder}/{DocumentFormats.Settings.Key}"),
                ("file", $"{Folder}/{DocumentFormats.Vocabulary.Key}"),
            ],
            rules);
    }
}
