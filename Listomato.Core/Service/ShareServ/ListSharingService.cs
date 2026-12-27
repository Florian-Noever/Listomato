using System.Buffers.Text;
using System.Text.RegularExpressions;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.AmountServ;

namespace Listomato.Core.Service.ShareServ;

public sealed partial class ListSharingService : IListSharingService
{
    private const string ListKey = "#list=";
    private const int MaxLines = 200;

    private readonly IAmountService _amounts;
    private readonly ShareAddress _address;
    private readonly Lazy<SharedListCode> _code;

    public ListSharingService(ICatalogRepository catalog, LanguagePack language, IAmountService amounts, ShareAddress address)
    {
        _amounts = amounts;
        _address = address;
        _code = new Lazy<SharedListCode>(() => new SharedListCode(catalog.LoadShareNumbers(), language));
    }

    public string CreateLink(ShoppingList list)
    {
        ArgumentNullException.ThrowIfNull(list);

        var shared = new SharedList(list.Name, [.. list.Items.Where(item => !item.IsChecked).Select(item => new ParsedEntry(item.Name, item.Amount))]);
        var bytes = _code.Value.Write(shared);
        return _address.Url + ListKey + Base64Url.EncodeToString([.. bytes, GetChecksum(bytes)]);
    }

    public bool IsList(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return LinkPattern.IsMatch(text) || ReadLines(text).Entries.Count > 1;
    }

    public SharedList? Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var list = LinkPattern.Match(text) is { Success: true } link ? ReadLink(link.Groups[1].Value) : ReadLines(text);
        return list.Entries.Count == 0 ? null : list;
    }

    private SharedList ReadLink(string code)
    {
        try
        {
            var bytes = Base64Url.DecodeFromChars(code);
            if (bytes is not [.. var content, var checksum] || checksum != GetChecksum(content))
                throw new InvalidDataException("The checksum is wrong.");

            return _code.Value.Read(content);
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException)
        {
            throw new ShareLinkException("The link is damaged.", ex);
        }
    }

    /// <summary>Takes every line for an entry. A first line without a bullet above others that have one is the name of the list.</summary>
    private SharedList ReadLines(string text)
    {
        string[] lines = [.. text.Split('\n', StringSplitOptions.TrimEntries).Where(line => line.Any(char.IsLetterOrDigit)).Take(MaxLines)];
        var hasName = lines.Length > 1 && !BulletPattern.IsMatch(lines[0]) && lines.Skip(1).All(BulletPattern.IsMatch);
        return new SharedList(
            hasName ? lines[0].TrimEnd(':') : null,
            [.. lines.Skip(hasName ? 1 : 0).Select(line => _amounts.Split(BulletPattern.Replace(line, "")))]);
    }

    /// <summary>Computes a CRC-8, which reveals links that were cut off or changed on their way.</summary>
    internal static byte GetChecksum(byte[] bytes)
    {
        const int polynomial = 0x07;

        var checksum = 0;
        foreach (var value in bytes)
        {
            checksum ^= value;
            for (var bit = 0; bit < 8; bit++)
                checksum = (checksum & 0x80) != 0 ? (checksum << 1 ^ polynomial) & 0xFF : checksum << 1;
        }

        return (byte)checksum;
    }

    [GeneratedRegex(ListKey + "([A-Za-z0-9_-]+)")]
    private static partial Regex LinkPattern { get; }

    /// <summary>The signs notes and messages put in front of the lines of a list, such as "- [ ]", "•" and "1.".</summary>
    [GeneratedRegex(@"^(?:\s|[-*•·–☐☑✓✔□▢]|\[[ xX]?\]|\d+[.)](?=\s))+")]
    private static partial Regex BulletPattern { get; }
}
