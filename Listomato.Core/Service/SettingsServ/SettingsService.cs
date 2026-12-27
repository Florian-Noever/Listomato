using Listomato.Core.Data.Settings;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AppDataServ;

using Microsoft.Extensions.Logging;

namespace Listomato.Core.Service.SettingsServ;

public sealed class SettingsService : ISettingsService
{
    public AppSettings Current => _stored.Current;

    public event Action? Changed;

    private readonly StoredValue<AppSettings> _stored;

    public SettingsService(IDocumentRepository<AppSettings> repository, IUnreadableDataService unreadable, ILogger<SettingsService> logger)
    {
        _stored = new StoredValue<AppSettings>(new AppSettings(), repository, unreadable, logger);
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var before = Current;
        await _stored.LoadAsync(cancellationToken);
        if (Current != before)
            Changed?.Invoke();
    }

    public void Update(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);

        var changed = change(Current);
        if (changed == Current)
            return;

        _stored.Replace(changed);
        Changed?.Invoke();
    }

    public Task FlushAsync() => _stored.FlushAsync();
}
