namespace Listomato.Core.Service.ShareServ;

/// <summary>Puts values together bit by bit, the highest bit of each first.</summary>
internal sealed class BitWriter
{
    private const int BitsPerByte = 8;

    private readonly List<byte> _bytes = [];
    private int _length;

    public void WriteBit(bool bit)
    {
        if (_length % BitsPerByte == 0)
            _bytes.Add(0);
        if (bit)
            _bytes[^1] |= (byte)(0x80 >> _length % BitsPerByte);
        _length++;
    }

    public void Write(int value, int bits)
    {
        for (var bit = bits - 1; bit >= 0; bit--)
            WriteBit((value >> bit & 1) != 0);
    }

    /// <summary>Writes a number of any size in groups of bits, each with a bit in front that tells whether another one follows.</summary>
    public void WriteNumber(long value, int groupBits)
    {
        var rest = value >> groupBits;
        WriteBit(rest > 0);
        Write((int)(value & (1 << groupBits) - 1), groupBits);
        if (rest > 0)
            WriteNumber(rest, groupBits);
    }

    /// <summary>Returns everything written so far, filled up with zeros to whole bytes.</summary>
    public byte[] ToArray() => [.. _bytes];
}
