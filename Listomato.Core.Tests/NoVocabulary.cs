using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Vocabulary;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Tests;

/// <summary>A user the app knows nothing about.</summary>
internal sealed class NoVocabulary : IVocabularyService
{
    public IReadOnlyCollection<PersonalWord> Words => [];

    public event Action? Changed
    {
        add { }
        remove { }
    }

    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public PersonalWord? Find(string text) => null;

    public void SetLook(string name, string? icon, Department? department) => throw new NotSupportedException();

    public void Remember(string name) => throw new NotSupportedException();

    public void CountPurchase(string name) => throw new NotSupportedException();

    public double GetHabit(PersonalWord word) => 0;

    public IReadOnlyList<PersonalWord> GetHabits() => [];

    public Task FlushAsync() => Task.CompletedTask;
}
