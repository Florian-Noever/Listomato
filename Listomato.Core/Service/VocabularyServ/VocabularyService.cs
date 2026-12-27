using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Vocabulary;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.TranslationServ;

using Microsoft.Extensions.Logging;

namespace Listomato.Core.Service.VocabularyServ;

public sealed class VocabularyService : IVocabularyService
{
    private static readonly TimeSpan _samePurchase = TimeSpan.FromHours(12);
    private static readonly TimeSpan _halfLife = TimeSpan.FromDays(60);

    public IReadOnlyCollection<PersonalWord> Words => _words.Values;

    public event Action? Changed;

    private readonly StoredValue<PersonalVocabulary> _stored;
    private readonly IArticleMatcher _matcher;
    private readonly ITranslationService _translations;
    private readonly TimeProvider _timeProvider;
    private Dictionary<string, PersonalWord> _words = [];

    public VocabularyService(
        IDocumentRepository<PersonalVocabulary> repository,
        IArticleMatcher matcher,
        ITranslationService translations,
        IUnreadableDataService unreadable,
        TimeProvider timeProvider,
        ILogger<VocabularyService> logger)
    {
        _matcher = matcher;
        _translations = translations;
        _timeProvider = timeProvider;
        _stored = new StoredValue<PersonalVocabulary>(translations.Translate(new PersonalVocabulary()), repository, unreadable, logger);
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _stored.LoadAsync(cancellationToken);
        if (_translations.Translate(_stored.Current) is var translated && translated != _stored.Current)
            _stored.Replace(translated);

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

    public void Remember(string name) => Learn(name, word => word);

    public void CountPurchase(string name)
    {
        var now = _timeProvider.GetUtcNow();
        Learn(name, word => WasJustBought(word, now) ? word : word with { Purchases = word.Purchases + 1, LastPurchase = now });
    }

    public double GetHabit(PersonalWord word)
    {
        ArgumentNullException.ThrowIfNull(word);
        return word.LastPurchase is { } last ? word.Purchases * Math.Pow(0.5, (_timeProvider.GetUtcNow() - last) / _halfLife) : 0;
    }

    public IReadOnlyList<PersonalWord> GetHabits()
    {
        var now = _timeProvider.GetUtcNow();
        return [.. _words.Values.Where(word => word.Purchases > 0 && !WasJustBought(word, now)).OrderByDescending(GetHabit)];
    }

    public Task FlushAsync() => _stored.FlushAsync();

    private static bool WasJustBought(PersonalWord word, DateTimeOffset now) => now - word.LastPurchase < _samePurchase;

    private void Learn(string name, Func<PersonalWord, PersonalWord> change)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var before = Find(name);
        var after = change(before ?? new PersonalWord { Name = name.Trim() });
        if (after == before)
            return;

        _words[_matcher.GetKey(name)] = after;
        _stored.Replace(_stored.Current with { Words = [.. _words.Values] });
        Changed?.Invoke();
    }
}
