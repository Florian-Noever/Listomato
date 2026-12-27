using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Vocabulary;

namespace Listomato.Core.Service.VocabularyServ;

/// <summary>Remembers what the user buys and has chosen for the entries of the lists, and stores every change right away.</summary>
public interface IVocabularyService
{
    /// <summary>Everything the app has learned something about.</summary>
    IReadOnlyCollection<PersonalWord> Words { get; }

    /// <summary>Raised after something was learned.</summary>
    event Action? Changed;

    /// <summary>Loads what was learned so far; the app starts from scratch when the storage cannot be read.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>What is known about an entry, whatever form its words are in; null when it is new.</summary>
    PersonalWord? Find(string text);

    /// <summary>Remembers the symbol and the department for an entry; null stands for the ones of the recognized article.</summary>
    void SetLook(string name, string? icon, Department? department);

    /// <summary>Remembers that an entry is written this way on purpose, so that it is not taken for a typing mistake.</summary>
    void Remember(string name);

    /// <summary>Counts a purchase. Ticking the same entry again soon after does not count twice.</summary>
    void CountPurchase(string name);

    /// <summary>How much of a habit it is to buy something; every purchase adds to it, and old ones count less and less.</summary>
    double GetHabit(PersonalWord word);

    /// <summary>What the user usually buys, the strongest habit first, without what was bought just now.</summary>
    IReadOnlyList<PersonalWord> GetHabits();

    /// <summary>Completes once every change made so far is stored.</summary>
    Task FlushAsync();
}
