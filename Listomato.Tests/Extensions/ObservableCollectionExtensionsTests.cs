using System.Collections.ObjectModel;

using Listomato.Extensions;

namespace Listomato.Tests.Extensions;

public sealed class ObservableCollectionExtensionsTests
{
    [Theory]
    [InlineData("", "abc")]
    [InlineData("abc", "")]
    [InlineData("abc", "abc")]
    [InlineData("abc", "cab")]
    [InlineData("abcd", "bxda")]
    public void SyncWith_Target_MakesTheCollectionEqualToIt(string before, string target)
    {
        var collection = new ObservableCollection<char>(before);

        collection.SyncWith([.. target]);

        Assert.Equal([.. target], collection);
    }

    [Fact]
    public void SyncWith_OneMoreItem_ChangesNothingElse()
    {
        var collection = new ObservableCollection<char>("abd");
        var changes = 0;
        collection.CollectionChanged += (_, _) => changes++;

        collection.SyncWith([.. "abcd"]);

        Assert.Equal(1, changes);
    }
}
