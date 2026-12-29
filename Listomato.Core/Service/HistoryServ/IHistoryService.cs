using Listomato.Core.Data.History;

namespace Listomato.Core.Service.HistoryServ;

/// <summary>Remembers on this device what was bought when, so that a year can be looked back on.</summary>
public interface IHistoryService
{
    PurchaseHistory Current { get; }

    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Notes an item that was ticked off. It belongs to the trip that is under way, or starts a new one.</summary>
    void AddPurchase(string name);

    /// <summary>Takes an item back that was ticked off by mistake, as long as the trip is still under way.</summary>
    void RemovePurchase(string name);

    void AddSharing();

    /// <summary>Forgets everything, and returns it for <see cref="Restore"/>.</summary>
    PurchaseHistory Clear();

    void Restore(PurchaseHistory history);

    /// <summary>Completes once every change made so far is stored.</summary>
    Task FlushAsync();
}
