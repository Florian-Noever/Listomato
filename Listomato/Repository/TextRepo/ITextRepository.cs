using Listomato.Data;

namespace Listomato.Repository.TextRepo;

public interface ITextRepository
{
    /// <summary>Loads the texts of a language by its code, such as "de" or "pt-BR".</summary>
    AppTexts Load(string languageCode);
}
