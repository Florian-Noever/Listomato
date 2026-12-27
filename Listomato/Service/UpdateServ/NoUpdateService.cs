namespace Listomato.Service.UpdateServ;

public sealed class NoUpdateService : IUpdateService
{
    public bool IsSupported => false;

    public Task<string?> PrepareAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);

    public void Restart() => throw new NotSupportedException("This copy of the app does not update itself.");
}
