namespace Listomato.Service.ItemRemovalServ;

/// <summary>Takes items off the list and offers to put them back.</summary>
public interface IItemRemovalService
{
    void Remove(Guid itemId);
    void RemoveChecked();
}
