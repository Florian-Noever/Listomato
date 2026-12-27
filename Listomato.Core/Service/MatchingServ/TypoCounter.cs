namespace Listomato.Core.Service.MatchingServ;

/// <summary>
/// Counts the typing mistakes between one word and others: letters that are missing, added, wrong or swapped with their
/// neighbour. This is Hyyrö's bit-parallel form of the restricted Damerau-Levenshtein distance, which keeps a whole column
/// of the distance table in the bits of one machine word.
/// </summary>
internal sealed class TypoCounter
{
    public const int MaxLength = 64;

    private readonly ulong[] _positions = new ulong[Alphabet.Size];
    private readonly int _length;

    public TypoCounter(ReadOnlySpan<byte> word)
    {
        ArgumentOutOfRangeException.ThrowIfZero(word.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(word.Length, MaxLength);

        _length = word.Length;
        for (var i = 0; i < word.Length; i++)
            if (word[i] != Alphabet.Unknown)
                _positions[word[i]] |= 1UL << i;
    }

    /// <summary>The mistakes between both words, or <paramref name="limit"/> + 1 when there are more than the limit.</summary>
    public int CountTo(ReadOnlySpan<byte> other, int limit)
    {
        var column = new Column();
        var count = _length;
        for (var i = 0; i < other.Length; i++)
        {
            count += column.Advance(_positions[other[i]], _length);
            if (count - (other.Length - 1 - i) > limit)
                return limit + 1;
        }

        return count;
    }

    /// <summary>The fewest mistakes between the word and any beginning of the other one, or <paramref name="limit"/> + 1.</summary>
    public int CountToStartOf(ReadOnlySpan<byte> other, int limit)
    {
        var column = new Column();
        var compared = other[..Math.Min(other.Length, _length + limit)];
        var count = _length;
        var fewest = limit + 1;
        for (var i = 0; i < compared.Length; i++)
        {
            count += column.Advance(_positions[compared[i]], _length);
            fewest = Math.Min(fewest, count);
            if (Math.Min(fewest, count - (compared.Length - 1 - i)) > limit)
                break;
        }

        return fewest;
    }

    /// <summary>One column of the distance table, stored as the differences between its neighbouring cells.</summary>
    private struct Column
    {
        private ulong _increases = ulong.MaxValue;
        private ulong _decreases;
        private ulong _diagonals;
        private ulong _previousMatches;

        public Column()
        {
        }

        /// <summary>Moves on to the next letter and returns by how much the count in the given row changes.</summary>
        public int Advance(ulong matches, int row)
        {
            var swaps = ((~_diagonals & matches) << 1) & _previousMatches;
            _diagonals = (((matches & _increases) + _increases) ^ _increases) | matches | _decreases | swaps;

            var grows = _decreases | ~(_diagonals | _increases);
            var shrinks = _diagonals & _increases;
            var change = (int)((grows >> (row - 1)) & 1) - (int)((shrinks >> (row - 1)) & 1);

            grows = (grows << 1) | 1;
            shrinks <<= 1;
            _increases = shrinks | ~(_diagonals | grows);
            _decreases = grows & _diagonals;
            _previousMatches = matches;
            return change;
        }
    }
}
