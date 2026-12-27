using Listomato.Core.Service.AppDataServ;

namespace Listomato.Core.Tests.Service.AppDataServ;

public sealed class SaveQueueTests
{
    private readonly List<string> _saved = [];
    private readonly List<Exception> _failures = [];

    [Fact]
    public async Task Enqueue_WhileSaving_SkipsStatesThatWereReplaced()
    {
        var firstWrite = new TaskCompletionSource();
        var queue = new SaveQueue<string>(state => SaveAsync(state, _saved.Count == 0 ? firstWrite.Task : Task.CompletedTask), _failures.Add);

        queue.Enqueue("first");
        queue.Enqueue("second");
        queue.Enqueue("third");
        firstWrite.SetResult();
        await queue.WhenSavedAsync();

        Assert.Equal(["first", "third"], _saved);
    }

    [Fact]
    public async Task Enqueue_AfterEverythingWasSaved_SavesAgain()
    {
        var queue = new SaveQueue<string>(state => SaveAsync(state, Task.CompletedTask), _failures.Add);

        queue.Enqueue("first");
        await queue.WhenSavedAsync();
        queue.Enqueue("second");
        await queue.WhenSavedAsync();

        Assert.Equal(["first", "second"], _saved);
    }

    [Fact]
    public async Task Enqueue_AfterAFailedSave_StillSaves()
    {
        var queue = new SaveQueue<string>(state => state == "broken" ? Task.FromException(new IOException()) : SaveAsync(state, Task.CompletedTask), _failures.Add);

        queue.Enqueue("broken");
        await queue.WhenSavedAsync();
        queue.Enqueue("next");
        await queue.WhenSavedAsync();

        Assert.IsType<IOException>(Assert.Single(_failures));
        Assert.Equal(["next"], _saved);
    }

    [Fact]
    public async Task Enqueue_FromManyThreads_SavesTheLastState()
    {
        const int Count = 1000;
        var queue = new SaveQueue<string>(state => SaveAsync(state, Task.Delay(1)), _failures.Add);

        await Parallel.ForAsync(0, Count, TestContext.Current.CancellationToken, (_, _) =>
        {
            queue.Enqueue("early");
            return ValueTask.CompletedTask;
        });
        queue.Enqueue("last");
        await queue.WhenSavedAsync();

        Assert.Empty(_failures);
        Assert.Equal("last", _saved[^1]);
    }

    private async Task SaveAsync(string state, Task write)
    {
        _saved.Add(state);
        await write;
    }
}
