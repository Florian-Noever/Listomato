using Listomato.Core.Data.Catalog;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.VocabularyServ;

namespace Listomato.Core.Service.LookServ;

public sealed class LookService : ILookService
{
    private readonly IArticleMatcher _matcher;
    private readonly IVocabularyService _vocabulary;
    private readonly Dictionary<string, ItemLook> _recognized = [];

    public LookService(IArticleMatcher matcher, IVocabularyService vocabulary)
    {
        _matcher = matcher;
        _vocabulary = vocabulary;
    }

    public ItemLook GetLook(string name)
    {
        var recognized = GetRecognizedLook(name);
        return _vocabulary.Find(name) is { } word ? new ItemLook(word.Icon ?? recognized.Icon, word.Department ?? recognized.Department) : recognized;
    }

    public ItemLook GetRecognizedLook(string name)
    {
        if (!_recognized.TryGetValue(name, out var look))
            _recognized[name] = look = _matcher.Match(name)?.Word.Article is { } article ? new ItemLook(article.Icon, article.Department) : new ItemLook(null, Department.Other);

        return look;
    }
}
