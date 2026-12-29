using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;

namespace Listomato.Core.Service.ShareServ;

/// <summary>
/// Packs a list into as few bytes as possible. What is spelled exactly like the usual word of an article goes in as its number,
/// so that it is shown in the language of the reader, and everything else as text.
/// </summary>
internal sealed class SharedListCode
{
    public const int Version = 1;

    private const int VersionBits = 4;
    private const int CountGroupBits = 4;
    private const int MaxCount = 1000;

    private const int CommonArticleBits = 7;
    private const int ArticleBits = 10;
    private const int UnitBits = 6;

    private const int DecimalsBits = 2;
    private const int MaxDecimals = 3;
    private const int ValueGroupBits = 3;

    private readonly TextCode _texts;
    private readonly ShareNumbers _numbers;
    private readonly Dictionary<string, int> _numbersByName;
    private readonly Dictionary<string, string> _namesById;
    private readonly IReadOnlyList<string> _counters;

    public SharedListCode(ShareCode code, LanguagePack language)
    {
        _texts = new TextCode(code.LetterCodes);
        _numbers = code.Numbers;
        _counters = language.Amounts.Counters;
        _namesById = language.Words.Where(word => word.Use == WordUse.Preferred).ToDictionary(word => word.Article.Id, word => word.Text);
        _numbersByName = _numbers.Articles.Index().ToDictionary(article => _namesById[article.Item], article => article.Index);
    }

    public byte[] Write(SharedList list)
    {
        var writer = new BitWriter();
        writer.Write(Version, VersionBits);
        WriteOptional(writer, list.Name, _texts.Write);

        ParsedEntry[] entries = [.. list.Entries.Take(MaxCount)];
        writer.WriteNumber(entries.Length, CountGroupBits);
        foreach (var entry in entries)
            WriteEntry(writer, entry);
        return writer.ToArray();
    }

    /// <exception cref="ShareLinkException">A newer version of the app has written the list.</exception>
    /// <exception cref="InvalidDataException">The bytes hold no list.</exception>
    public SharedList Read(byte[] bytes)
    {
        var reader = new BitReader(bytes);
        if (reader.Read(VersionBits) is var version && version > Version)
            throw new ShareLinkException($"The link has version {version}, but the app knows only version {Version}.") { IsFromNewerVersion = true };

        var name = ReadOptional(reader, _texts.Read);
        var count = reader.ReadNumber(CountGroupBits);
        if (count > MaxCount)
            throw new InvalidDataException($"The list has {count} items.");

        return new SharedList(name, [.. Enumerable.Range(0, (int)count).Select(_ => ReadEntry(reader))]);
    }

    private void WriteEntry(BitWriter writer, ParsedEntry entry)
    {
        var isKnown = _numbersByName.TryGetValue(entry.Name, out var number);
        writer.WriteBit(!isKnown);
        if (isKnown)
            WriteArticle(writer, number);
        else
            _texts.Write(writer, entry.Name);
        WriteOptional(writer, entry.Amount, WriteAmount);
    }

    private ParsedEntry ReadEntry(BitReader reader)
    {
        var name = reader.ReadBit() ? _texts.Read(reader) : _namesById[Get(_numbers.Articles, reader.Read(reader.ReadBit() ? ArticleBits : CommonArticleBits))];
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidDataException("An item has no name.");

        return new ParsedEntry(name, ReadOptional(reader, ReadAmount));
    }

    private static void WriteArticle(BitWriter writer, int number)
    {
        var isCommon = number < 1 << CommonArticleBits;
        writer.WriteBit(!isCommon);
        writer.Write(number, isCommon ? CommonArticleBits : ArticleBits);
    }

    private void WriteAmount(BitWriter writer, Amount amount)
    {
        writer.WriteBit(amount.Value is not null);
        if (amount.Value is { } value)
            WriteValue(writer, value);
        WriteOptional(writer, amount.Unit is { } unit && _counters.Contains(unit) ? null : amount.Unit, WriteUnit);
        WriteOptional(writer, amount.Size, WriteAmount);
    }

    private Amount ReadAmount(BitReader reader) => ReadPlainAmount(reader) with { Size = ReadOptional(reader, ReadSize) };

    /// <summary>Reads what each one holds. It has no size of its own, as a manipulated link could otherwise nest them without an end.</summary>
    private Amount ReadSize(BitReader reader)
    {
        var size = ReadPlainAmount(reader);
        return reader.ReadBit() ? throw new InvalidDataException("An amount is nested too deeply.") : size;
    }

    private Amount ReadPlainAmount(BitReader reader)
    {
        decimal? value = reader.ReadBit() ? ReadValue(reader) : null;
        return new Amount(value, ReadOptional(reader, ReadUnit));
    }

    private static void WriteValue(BitWriter writer, decimal value)
    {
        var decimals = 0;
        while (decimals < MaxDecimals && !decimal.IsInteger(value))
        {
            value *= 10;
            decimals++;
        }

        writer.Write(decimals, DecimalsBits);
        writer.WriteNumber((long)Math.Round(value), ValueGroupBits);
    }

    private static decimal ReadValue(BitReader reader)
    {
        var decimals = reader.Read(DecimalsBits);
        return new decimal(reader.ReadNumber(ValueGroupBits)) / (decimal)Math.Pow(10, decimals);
    }

    private void WriteUnit(BitWriter writer, string unit)
    {
        var number = _numbers.Units.Index().FirstOrDefault(known => known.Item == unit, (Index: -1, Item: unit)).Index;
        writer.WriteBit(number < 0);
        if (number < 0)
            _texts.Write(writer, unit);
        else
            writer.Write(number, UnitBits);
    }

    private string ReadUnit(BitReader reader) => reader.ReadBit() ? _texts.Read(reader) : Get(_numbers.Units, reader.Read(UnitBits));

    private static string Get(IReadOnlyList<string> names, int number) => number < names.Count ? names[number] : throw new InvalidDataException($"The number {number} is unknown.");

    private static void WriteOptional<T>(BitWriter writer, T? value, Action<BitWriter, T> write) where T : class
    {
        writer.WriteBit(value is not null);
        if (value is not null)
            write(writer, value);
    }

    private static T? ReadOptional<T>(BitReader reader, Func<BitReader, T> read) where T : class => reader.ReadBit() ? read(reader) : null;
}
