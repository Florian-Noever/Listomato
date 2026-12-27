using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class TypoCounterTests
{
    private const int NoLimit = 100;
    private const string Letters = "abcd";

    private static readonly Alphabet _alphabet = new([Letters + "efghijklmnopqrstuvwxyz"]);

    [Theory]
    [InlineData("tomate", "tomate", 0)]
    [InlineData("tomte", "tomate", 1)]
    [InlineData("tommate", "tomate", 1)]
    [InlineData("tomste", "tomate", 1)]
    [InlineData("tmoate", "tomate", 1)]
    [InlineData("milch", "tomate", 6)]
    public void CountTo_OtherWord_CountsMistakes(string typed, string word, int expected)
        => Assert.Equal(expected, CreateCounter(typed).CountTo(_alphabet.Encode(word), NoLimit));

    [Fact]
    public void CountTo_MoreMistakesThanTheLimit_ReturnsTheLimitPlusOne()
        => Assert.Equal(2, CreateCounter("milch").CountTo(_alphabet.Encode("tomate"), limit: 1));

    [Fact]
    public void Counts_OfRandomWords_AgreeWithTheDistanceTable()
    {
        var random = new Random(4711);
        for (var round = 0; round < 5000; round++)
        {
            var (typed, word) = (CreateWord(random), CreateWord(random));
            var table = CreateDistanceTable(typed, word);
            var counter = CreateCounter(typed);

            Assert.Equal(table[typed.Length, word.Length], counter.CountTo(_alphabet.Encode(word), NoLimit));
            Assert.Equal(Enumerable.Range(1, word.Length).Min(length => table[typed.Length, length]), counter.CountToStartOf(_alphabet.Encode(word), NoLimit));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(TypoCounter.MaxLength + 1)]
    public void Constructor_UnsupportedLength_Throws(int length)
        => Assert.Throws<ArgumentOutOfRangeException>(() => CreateCounter(new string('a', length)));

    private static TypoCounter CreateCounter(string word) => new(_alphabet.Encode(word));

    private static string CreateWord(Random random) => string.Concat(random.GetItems<char>(Letters, random.Next(1, 12)));

    private static int[,] CreateDistanceTable(string left, string right)
    {
        var table = new int[left.Length + 1, right.Length + 1];
        for (var row = 0; row <= left.Length; row++)
        {
            for (var column = 0; column <= right.Length; column++)
            {
                if (row == 0 || column == 0)
                {
                    table[row, column] = row + column;
                    continue;
                }

                var wrong = left[row - 1] == right[column - 1] ? 0 : 1;
                var fewest = Math.Min(table[row - 1, column - 1] + wrong, Math.Min(table[row - 1, column], table[row, column - 1]) + 1);
                if (row > 1 && column > 1 && left[row - 1] == right[column - 2] && left[row - 2] == right[column - 1])
                    fewest = Math.Min(fewest, table[row - 2, column - 2] + 1);
                table[row, column] = fewest;
            }
        }

        return table;
    }
}
