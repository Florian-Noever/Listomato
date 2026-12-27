using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Vocabulary;

namespace Listomato.Core.Service.TranslationServ;

/// <summary>Brings stored documents into the language of the app after the user has changed it. Entries the catalogue does not know stay as they are.</summary>
public interface ITranslationService
{
    ShoppingListFile Translate(ShoppingListFile lists);

    PersonalVocabulary Translate(PersonalVocabulary vocabulary);
}
