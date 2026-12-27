namespace Listomato.Core.Service.AppDataServ;

/// <summary>
/// Saves states in the background, one after another. A state that waits while an earlier one is being written gives way
/// to a newer one, and a failed save does not keep later ones from being written.
/// </summary>
internal sealed class SaveQueue<T> where T : class
{
    private readonly Func<T, Task> _saveAsync;
    private readonly Action<Exception> _onFailed;
    private readonly Lock _gate = new();
    private T? _waiting;
    private Task _saving = Task.CompletedTask;
    private bool _isSaving;

    public SaveQueue(Func<T, Task> saveAsync, Action<Exception> onFailed)
    {
        _saveAsync = saveAsync;
        _onFailed = onFailed;
    }

    public void Enqueue(T state)
    {
        ArgumentNullException.ThrowIfNull(state);

        lock (_gate)
        {
            _waiting = state;
            if (_isSaving)
                return;

            _isSaving = true;
            _saving = SaveWaitingAsync();
        }
    }

    /// <summary>Completes once everything enqueued so far is written.</summary>
    public Task WhenSavedAsync()
    {
        lock (_gate)
            return _saving;
    }

    private async Task SaveWaitingAsync()
    {
        while (TakeWaiting() is { } state)
        {
            try
            {
                await _saveAsync(state).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _onFailed(ex);
            }
        }
    }

    private T? TakeWaiting()
    {
        lock (_gate)
        {
            var state = _waiting;
            _waiting = null;
            _isSaving = state is not null;
            return state;
        }
    }
}
