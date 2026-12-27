using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Vocabulary;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.MatchingServ;

using Microsoft.Extensions.Logging;

namespace Listomato.Core.Service.VocabularyServ;

public sealed class VocabularyService : IVocabularyService
{
    public event Action? Changed;

    private readonly StoredValue<PersonalVocabulary> _stored;
    private readonly IArticleMatcher _matcher;
    private Dictionary<string, PersonalWord> _words = [];

    public VocabularyService(IDocumentRepository<PersonalVocabulary> repository, IArticleMatcher matcher, IUnreadableDataService unreadable, ILogger<VocabularyService> logger)
    {
        _matcher = matcher;
        _stored = new StoredValue<PersonalVocabulary>(new PersonalVocabulary(), repository, unreadable, logger);
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _stored.LoadAsync(cancellationToken);
        _words = _stored.Current.Words.GroupBy(word => _matcher.GetKey(word.Name)).ToDictionary(words => words.Key, words => words.Last());
        if (_words.Count > 0)
            Changed?.Invoke();
    }

    public PersonalWord? Find(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return _words.GetValueOrDefault(_matcher.GetKey(text));
    }

    public void SetLook(string name, string? icon, Department? department) => Learn(name, word => word with { Icon = icon, Department = department });

    public Task FlushAsync() => _stored.FlushAsync();

    private void Learn(string name, Func<PersonalWord, PersonalWord> change)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var before = Find(name) ?? new PersonalWord { Name = name.Trim() };
        var after = change(before);
        if (after == before)
            return;

        _words[_matcher.GetKey(name)] = after;
        _stored.Replace(new PersonalVocabulary { Words = [.. _words.Values] });
        Changed?.Invoke();
    }
}
