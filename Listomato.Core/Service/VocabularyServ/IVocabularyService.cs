using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Vocabulary;

namespace Listomato.Core.Service.VocabularyServ;

/// <summary>Remembers what the user has chosen for the entries of the lists, and stores every change right away.</summary>
public interface IVocabularyService
{
    /// <summary>Raised after something was learned.</summary>
    event Action? Changed;

    /// <summary>Loads what was learned so far; the app starts from scratch when the storage cannot be read.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>What is known about an entry, whatever form its words are in; null when it is new.</summary>
    PersonalWord? Find(string text);

    /// <summary>Remembers the symbol and the department for an entry; null stands for the ones of the recognized article.</summary>
    void SetLook(string name, string? icon, Department? department);

    /// <summary>Completes once every change made so far is stored.</summary>
    Task FlushAsync();
}
