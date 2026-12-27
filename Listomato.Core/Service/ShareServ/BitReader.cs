namespace Listomato.Core.Service.ShareServ;

/// <summary>Takes apart what a <see cref="BitWriter"/> has put together.</summary>
internal sealed class BitReader
{
    private const int BitsPerByte = 8;
    private const int MaxNumberBits = 60;

    private readonly byte[] _bytes;
    private int _position;

    public BitReader(byte[] bytes)
    {
        _bytes = bytes;
    }

    /// <exception cref="InvalidDataException">There are no more bits.</exception>
    public bool ReadBit()
    {
        if (_position == _bytes.Length * BitsPerByte)
            throw new InvalidDataException("The data ends too early.");

        var bit = (_bytes[_position / BitsPerByte] & 0x80 >> _position % BitsPerByte) != 0;
        _position++;
        return bit;
    }

    public int Read(int bits)
    {
        var value = 0;
        for (var i = 0; i < bits; i++)
            value = value << 1 | (ReadBit() ? 1 : 0);
        return value;
    }

    public long ReadNumber(int groupBits)
    {
        var value = 0L;
        for (var shift = 0; shift < MaxNumberBits; shift += groupBits)
        {
            var hasMore = ReadBit();
            value |= (long)Read(groupBits) << shift;
            if (!hasMore)
                return value;
        }

        throw new InvalidDataException("The data holds a number that is too large.");
    }
}
