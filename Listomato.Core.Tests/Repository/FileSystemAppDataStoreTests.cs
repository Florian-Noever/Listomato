using Listomato.Core.Repository.AppDataRepo;

namespace Listomato.Core.Tests.Repository;

public sealed class FileSystemAppDataStoreTests : IDisposable
{
    private const string Key = "shopping-lists.json";
    private const int Writes = 16;
    private const int ContentLength = 256 * 1024;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "listomato-tests", Guid.NewGuid().ToString("N"));
    private readonly FileSystemAppDataStore _store;

    public FileSystemAppDataStoreTests()
    {
        _store = new FileSystemAppDataStore(_directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task WriteAsync_ManyWritesOfOneKeyAtOnce_LeaveOneOfThemWholeAndNoOtherFile()
    {
        var writes = Enumerable.Range(1, Writes).Select(value => Task.Run(() => _store.WriteAsync(Key, Enumerable.Repeat((byte)value, ContentLength).ToArray(), TestContext.Current.CancellationToken)));

        await Task.WhenAll(writes);

        var stored = await _store.ReadAsync(Key, TestContext.Current.CancellationToken);
        Assert.NotNull(stored);
        Assert.Equal(ContentLength, stored.Length);
        Assert.All(stored, value => Assert.Equal(stored[0], value));
        Assert.Equal([Key], Directory.GetFiles(_directory).Select(Path.GetFileName));
    }

    [Fact]
    public async Task WriteAsync_NewLinuxUserWithoutAConfigurationFolder_CreatesIt()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Only Linux tells this folder through a variable.");
        const string variable = "XDG_CONFIG_HOME";
        var before = Environment.GetEnvironmentVariable(variable);
        Environment.SetEnvironmentVariable(variable, _directory);
        try
        {
            await new FileSystemAppDataStore().WriteAsync(Key, new byte[1], TestContext.Current.CancellationToken);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, before);
        }

        Assert.True(File.Exists(Path.Combine(_directory, "Listomato", Key)));
    }
}
