using Listomato.Core.Data.Settings;

namespace Listomato.Core.Service.SettingsServ;

/// <summary>Holds the settings and stores every change right away.</summary>
public interface ISettingsService
{
    AppSettings Current { get; }

    /// <summary>Raised after <see cref="Current"/> was replaced by changed settings.</summary>
    event Action? Changed;

    /// <summary>Loads the stored settings; the defaults stay in effect when the storage cannot be read.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    void Update(Func<AppSettings, AppSettings> change);

    /// <summary>Completes once every change made so far is stored.</summary>
    Task FlushAsync();
}
