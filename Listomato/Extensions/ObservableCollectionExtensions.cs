using System.Collections.ObjectModel;

namespace Listomato.Extensions;

public static class ObservableCollectionExtensions
{
    extension<T>(ObservableCollection<T> collection)
    {
        /// <summary>Turns the collection into the target with as few changes as needed, so that the rows of what stays are kept.</summary>
        public void SyncWith(IReadOnlyList<T> target)
        {
            for (var i = collection.Count - 1; i >= 0; i--)
                if (!target.Contains(collection[i]))
                    collection.RemoveAt(i);

            for (var i = 0; i < target.Count; i++)
            {
                var current = collection.IndexOf(target[i]);
                if (current < 0)
                    collection.Insert(i, target[i]);
                else if (current != i)
                    collection.Move(current, i);
            }
        }
    }
}
