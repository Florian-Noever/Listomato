using System.Diagnostics.CodeAnalysis;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Vocabulary;
using Listomato.Core.Repository.CatalogRepo;

namespace Listomato.Core.Service.TranslationServ;

public sealed class TranslationService : ITranslationService
{
    private readonly ICatalogRepository _catalog;
    private readonly LanguagePack _language;

    public TranslationService(ICatalogRepository catalog, LanguagePack language)
    {
        _catalog = catalog;
        _language = language;
    }

    public ShoppingListFile Translate(ShoppingListFile lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        if (!IsForeign(lists.Language))
            return lists with { Language = _language.Code };

        var foreign = _catalog.LoadLanguage(lists.Language);
        var translate = CreateTranslator(foreign);
        return lists with
        {
            Language = _language.Code,
            Lists = [.. lists.Lists.Select(list => list with { Items = [.. list.Items.Select(item => item with { Name = translate(item.Name), Amount = DropCounter(item.Amount, foreign.Amounts) })] })],
        };
    }

    public PersonalVocabulary Translate(PersonalVocabulary vocabulary)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);
        if (!IsForeign(vocabulary.Language))
            return vocabulary with { Language = _language.Code };

        var translate = CreateTranslator(_catalog.LoadLanguage(vocabulary.Language));
        return vocabulary with { Language = _language.Code, Words = [.. vocabulary.Words.Select(word => word with { Name = translate(word.Name) })] };
    }

    private bool IsForeign([NotNullWhen(true)] string? language) => language is not null && language != _language.Code && _catalog.Languages.Any(known => known.Code == language);

    private static Amount? DropCounter(Amount? amount, AmountRules rules) => amount?.Unit is { } unit && rules.Counters.Contains(unit) ? amount with { Unit = null } : amount;

    private Func<string, string> CreateTranslator(LanguagePack from)
    {
        var articles = from.Words.Where(word => word.Use != WordUse.Rare).ToDictionary(word => word.Text, word => word.Article.Id);
        var names = _language.Words.Where(word => word.Use == WordUse.Preferred).ToDictionary(word => word.Article.Id, word => word.Text);
        return name => articles.TryGetValue(name, out var id) ? names[id] : name;
    }
}
